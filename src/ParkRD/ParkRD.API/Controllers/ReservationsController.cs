using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkRD.API.Authentication;
using ParkRD.Domain.Entities;
using ParkRD.Application.Contract;
using ParkRD.Application.Dtos;

namespace ParkRD.API.Controllers
{
    [ApiController]
    [Route("api/reservations")]
    public class ReservationsController : ControllerBase
    {
        private readonly IReservationService _reservationService;

        public ReservationsController(IReservationService reservationService)
        {
            _reservationService = reservationService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<ReservationDto>> GetAll()
        {
            var result = User.IsInRole(UserRoles.Admin)
                ? _reservationService.GetAll()
                : _reservationService.GetByUser(User.GetUserId());

            return Ok(result.Data);
        }

        [HttpGet]
        [Route("active")]
        [Authorize(Roles = UserRoles.Admin)]
        public ActionResult<IEnumerable<ReservationDto>> GetActive()
        {
            var result = _reservationService.GetActive();

            return Ok(result.Data);
        }

        [HttpGet]
        [Route("by-user/{userId}")]
        public ActionResult<IEnumerable<ReservationDto>> GetByUser(int userId)
        {
            if (!User.CanAccessUser(userId))
            {
                return Forbid();
            }

            var result = _reservationService.GetByUser(userId);

            if (!result.Success)
            {
                return NotFound(result.Message);
            }

            return Ok(result.Data);
        }

        [HttpGet("{id}")]
        public ActionResult<ReservationDto> GetById(int id)
        {
            var result = _reservationService.GetById(id);

            if (!result.Success)
            {
                return NotFound(result.Message);
            }

            return User.CanAccessUser(result.Data!.UserId) ? Ok(result.Data) : NotFound();
        }

        [HttpGet("availability")]
        public IActionResult GetAvailability()
        {
            var result = _reservationService.GetActive();
            return Ok(result.Data?.Select(reservation => new
            {
                reservation.ParkingId,
                reservation.ReservationDate,
                reservation.StartTime,
                reservation.EndTime
            }));
        }

        [HttpPost]
        public ActionResult<int> Create(CreateReservationDto request)
        {
            if (!User.CanAccessUser(request.UserId))
            {
                return Forbid();
            }

            var result = _reservationService.Create(request);

            if (!result.Success)
            {
                return BadRequest(result.Message);
            }

            return Ok(new { Id = result.Data });
        }

        [Authorize(Roles = UserRoles.Admin)]
        [HttpPut("{id}")]
        public IActionResult Update(int id, UpdateReservationDto request)
        {
            var result = _reservationService.Update(id, request);

            if (!result.Success)
            {
                if (result.Message.Contains("not found"))
                {
                    return NotFound(result.Message);
                }

                return BadRequest(result.Message);
            }

            return NoContent();
        }

        [HttpPut("cancel/{id}")]
        public IActionResult Cancel(int id)
        {
            if (!User.IsInRole(UserRoles.Admin))
            {
                var reservation = _reservationService.GetById(id);
                if (!reservation.Success || !User.CanAccessUser(reservation.Data!.UserId))
                {
                    return NotFound();
                }
            }

            var result = _reservationService.Cancel(id);

            if (!result.Success)
            {
                if (result.Message.Contains("not found"))
                {
                    return NotFound(result.Message);
                }

                return BadRequest(result.Message);
            }

            return Ok(new { Cancelled = result.Data });
        }

        [Authorize(Roles = UserRoles.Admin)]
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            var result = _reservationService.Delete(id);

            if (!result.Success)
            {
                if (result.Message.Contains("not found"))
                {
                    return NotFound(result.Message);
                }

                return BadRequest(result.Message);
            }

            return NoContent();
        }
    }
}

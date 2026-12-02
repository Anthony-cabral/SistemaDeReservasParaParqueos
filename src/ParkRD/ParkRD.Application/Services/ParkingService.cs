using ParkRD.Application.Contract;
using ParkRD.Application.Core;
using ParkRD.Application.Dtos;
using ParkRD.Domain.Entities;
using ParkRD.Infrastructure.Interfaces;

namespace ParkRD.Application.Services
{
    public class ParkingService : IParkingService
    {
        private const decimal MaxRate = 9999999999999999.99m;
        private readonly IParkingRepository _parkingRepository;
        private readonly IReservationRepository _reservationRepository;

        public ParkingService(IParkingRepository parkingRepository, IReservationRepository reservationRepository)
        {
            _parkingRepository = parkingRepository;
            _reservationRepository = reservationRepository;
        }

        public ServiceResult<IEnumerable<ParkingDto>> GetAll()
        {
            var parkings = _parkingRepository.GetAll().Select(parking => new ParkingDto
            {
                Id = parking.Id,
                Code = parking.Code,
                Status = parking.Status,
                HourlyRate = parking.HourlyRate,
                DailyRate = parking.DailyRate,
                IsActive = parking.IsActive
            }).ToList();

            return new ServiceResult<IEnumerable<ParkingDto>>
            {
                Success = true,
                Data = parkings
            };
        }

        public ServiceResult<IEnumerable<ParkingDto>> GetAvailable()
        {
            var parkings = _parkingRepository.GetAll()
                .Where(parking => parking.Status == "Available" && parking.IsActive)
                .Select(parking => new ParkingDto
                {
                    Id = parking.Id,
                    Code = parking.Code,
                    Status = parking.Status,
                    HourlyRate = parking.HourlyRate,
                    DailyRate = parking.DailyRate,
                    IsActive = parking.IsActive
                }).ToList();

            return new ServiceResult<IEnumerable<ParkingDto>>
            {
                Success = true,
                Data = parkings
            };
        }

        public ServiceResult<IEnumerable<ParkingDto>> GetAvailableByDate(DateTime date, TimeSpan startTime, TimeSpan endTime)
        {
            if (endTime <= startTime)
            {
                return new ServiceResult<IEnumerable<ParkingDto>>
                {
                    Success = false,
                    Message = "The end time cannot be before the start time."
                };
            }

            var reservedParkingIds = _reservationRepository.GetAll()
                .Where(reservation =>
                    reservation.ReservationDate.Date == date.Date &&
                    reservation.Status != "Cancelled" &&
                    reservation.StartTime < endTime &&
                    reservation.EndTime > startTime)
                .Select(reservation => reservation.ParkingId)
                .ToList();

            var parkings = _parkingRepository.GetAll()
                .Where(parking =>
                    parking.Status == "Available" &&
                    parking.IsActive &&
                    !reservedParkingIds.Contains(parking.Id))
                .Select(parking => new ParkingDto
                {
                    Id = parking.Id,
                    Code = parking.Code,
                    Status = parking.Status,
                    HourlyRate = parking.HourlyRate,
                    DailyRate = parking.DailyRate,
                    IsActive = parking.IsActive
                }).ToList();

            return new ServiceResult<IEnumerable<ParkingDto>>
            {
                Success = true,
                Data = parkings
            };
        }

        public ServiceResult<ParkingDto> GetById(int id)
        {
            var parking = _parkingRepository.GetById(id);

            if (parking == null)
            {
                return new ServiceResult<ParkingDto>
                {
                    Success = false,
                    Message = "No se encontró el parqueo seleccionado."
                };
            }

            var response = new ParkingDto
            {
                Id = parking.Id,
                Code = parking.Code,
                Status = parking.Status,
                HourlyRate = parking.HourlyRate,
                DailyRate = parking.DailyRate,
                IsActive = parking.IsActive
            };

            return new ServiceResult<ParkingDto>
            {
                Success = true,
                Data = response
            };
        }

        public ServiceResult<int> Create(CreateParkingDto request)
        {
            var validation = Validate(request.Code, request.HourlyRate, request.DailyRate);

            if (!validation.Success)
            {
                return new ServiceResult<int> { Success = false, Message = validation.Message };
            }

            var code = request.Code.Trim();
            using var transaction = _parkingRepository.BeginWrite();
            var codeExists = _parkingRepository.CodeExists(code);

            if (codeExists)
            {
                return new ServiceResult<int>
                {
                    Success = false,
                    Message = "El código de parqueo ya está registrado."
                };
            }

            var parking = new Parkings
            {
                Code = code,
                Status = "Available",
                HourlyRate = request.HourlyRate,
                DailyRate = request.DailyRate,
                IsActive = true
            };

            _parkingRepository.Create(parking);
            _parkingRepository.SaveChanges();
            transaction.Commit();

            return new ServiceResult<int>
            {
                Success = true,
                Data = parking.Id
            };
        }

        public ServiceResult<bool> Update(int id, UpdateParkingDto request)
        {
            if (id != request.Id)
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "El parqueo seleccionado no coincide con los datos enviados."
                };
            }

            var validation = Validate(request.Code, request.HourlyRate, request.DailyRate);

            if (!validation.Success)
            {
                return validation;
            }

            if (request.Status != null && string.IsNullOrWhiteSpace(request.Status))
            {
                return new ServiceResult<bool> { Success = false, Message = "El estado del parqueo es obligatorio." };
            }

            using var transaction = _parkingRepository.BeginWrite();
            var existing = _parkingRepository.GetById(id);

            if (existing == null)
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "No se encontró el parqueo seleccionado."
                };
            }

            var code = request.Code.Trim();
            var codeExists = _parkingRepository.CodeExists(code, id);

            if (codeExists)
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "El código de parqueo ya está registrado."
                };
            }

            existing.Code = code;
            existing.Status = request.Status ?? existing.Status;
            existing.HourlyRate = request.HourlyRate;
            existing.DailyRate = request.DailyRate;
            existing.IsActive = request.IsActive;

            _parkingRepository.SaveChanges();
            transaction.Commit();

            return new ServiceResult<bool>
            {
                Success = true,
                Data = true
            };
        }

        public ServiceResult<bool> Delete(int id)
        {
            var existing = _parkingRepository.GetById(id);

            if (existing == null)
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "No se encontró el parqueo seleccionado."
                };
            }

            if (_reservationRepository.HasByParking(id) || !_parkingRepository.TryDelete(existing))
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "No se puede eliminar un parqueo con reservas asociadas."
                };
            }

            return new ServiceResult<bool>
            {
                Success = true,
                Data = true
            };
        }

        private ServiceResult<bool> Validate(string code, decimal hourlyRate, decimal dailyRate)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "El código de parqueo es obligatorio."
                };
            }

            if (hourlyRate <= 0 || hourlyRate > MaxRate || hourlyRate != decimal.Round(hourlyRate, 2))
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "La tarifa por hora debe ser mayor que cero, con hasta 16 enteros y 2 decimales."
                };
            }

            if (dailyRate <= 0 || dailyRate > MaxRate || dailyRate != decimal.Round(dailyRate, 2))
            {
                return new ServiceResult<bool>
                {
                    Success = false,
                    Message = "La tarifa por día debe ser mayor que cero, con hasta 16 enteros y 2 decimales."
                };
            }

            return new ServiceResult<bool>
            {
                Success = true
            };
        }
    }
}
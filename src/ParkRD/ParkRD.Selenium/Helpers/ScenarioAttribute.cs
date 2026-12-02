using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace ParkRD.Selenium.Helpers
{
    [AttributeUsage(AttributeTargets.Method)]
    public class ScenarioAttribute : NUnitAttribute, IApplyToTest
    {
        public const string Correct = "Prueba de funcionamiento correcto";
        public const string Negative = "Prueba negativa";
        public const string Boundary = "Prueba de límites";

        private readonly string _story;
        private readonly string _case;
        private readonly string _jira;
        private readonly string _type;
        private readonly string _description;

        public ScenarioAttribute(string story, string testCase, string jira, string type, string description)
        {
            _story = story;
            _case = testCase;
            _jira = jira;
            _type = type;
            _description = description;
        }

        public void ApplyToTest(Test test)
        {
            test.Properties.Set("Story", _story);
            test.Properties.Set("Case", _case);
            test.Properties.Set("Jira", _jira);
            test.Properties.Set("Type", _type);
            test.Properties.Set("Description", _description);
            test.Properties.Add("Category", _story);
        }
    }
}

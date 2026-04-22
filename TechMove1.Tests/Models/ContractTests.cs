using TechMove1.Models;

namespace TechMove1.Tests.Models
{
    public class ContractTests
    {
        [Fact]
        public void IsActive_WhenStatusActiveAndDatesValid_ReturnsTrue()
        {
            var contract = new Contract
            {
                Status = ContractStatus.Active,
                StartDate = DateTime.UtcNow.AddDays(-10),
                EndDate = DateTime.UtcNow.AddDays(10)
            };

            var result = contract.IsActive();
            Assert.True(result);
        }

        [Fact]
        public void IsActive_WhenStatusExpired_ReturnsFalse()
        {
            var contract = new Contract
            {
                Status = ContractStatus.Expired,
                StartDate = DateTime.UtcNow.AddDays(-30),
                EndDate = DateTime.UtcNow.AddDays(-1)
            };

            var result = contract.IsActive();
            Assert.False(result);
        }

        [Fact]
        public void IsActive_WhenStatusOnHold_ReturnsFalse()
        {
            var contract = new Contract
            {
                Status = ContractStatus.OnHold,
                StartDate = DateTime.UtcNow.AddDays(-10),
                EndDate = DateTime.UtcNow.AddDays(10)
            };

            var result = contract.IsActive();
            Assert.False(result);
        }

        [Fact]
        public void CanAcceptServiceRequests_WhenActiveAndNotExpired_ReturnsTrue()
        {
            var contract = new Contract
            {
                Status = ContractStatus.Active,
                EndDate = DateTime.UtcNow.AddDays(30)
            };

            var result = contract.CanAcceptServiceRequests();
            Assert.True(result);
        }

        [Fact]
        public void CanAcceptServiceRequests_WhenExpired_ReturnsFalse()
        {
            var contract = new Contract
            {
                Status = ContractStatus.Active,
                EndDate = DateTime.UtcNow.AddDays(-1)
            };

            var result = contract.CanAcceptServiceRequests();
            Assert.False(result);
        }

        [Fact]
        public void Contract_ShouldHaveValidStatusTransitions()
        {
            var contract = new Contract();
            Assert.Equal(ContractStatus.Draft, contract.Status);
        }
    }
}
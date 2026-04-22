using TechMove1.Models;

namespace TechMove1.Tests.Models
{
    public class ServiceRequestTests
    {
        [Fact]
        public void IsEditable_WhenStatusPending_ReturnsTrue()
        {
            var request = new ServiceRequest { Status = RequestStatus.Pending };
            var result = request.IsEditable();
            Assert.True(result);
        }

        [Fact]
        public void IsEditable_WhenStatusRejected_ReturnsTrue()
        {
            var request = new ServiceRequest { Status = RequestStatus.Rejected };
            var result = request.IsEditable();
            Assert.True(result);
        }

        [Fact]
        public void IsEditable_WhenStatusApproved_ReturnsFalse()
        {
            var request = new ServiceRequest { Status = RequestStatus.Approved };
            var result = request.IsEditable();
            Assert.False(result);
        }

        [Fact]
        public void IsEditable_WhenStatusInProgress_ReturnsFalse()
        {
            var request = new ServiceRequest { Status = RequestStatus.InProgress };
            var result = request.IsEditable();
            Assert.False(result);
        }

        [Fact]
        public void IsEditable_WhenStatusCompleted_ReturnsFalse()
        {
            var request = new ServiceRequest { Status = RequestStatus.Completed };
            var result = request.IsEditable();
            Assert.False(result);
        }

        [Fact]
        public void ServiceRequest_ShouldHavePendingStatusByDefault()
        {
            var request = new ServiceRequest();
            Assert.Equal(RequestStatus.Pending, request.Status);
        }
    }
}
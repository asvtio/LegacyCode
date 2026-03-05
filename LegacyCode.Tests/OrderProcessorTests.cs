using Xunit;
using Moq;
using System;
using LegacyCode; 

namespace LegacyCode.Tests 
{
    public class OrderProcessorTests
    {
        private readonly Mock<IDatabase> _databaseMock;
        private readonly Mock<IEmailService> _emailServiceMock;
        private readonly OrderProcessor _processor;

        public OrderProcessorTests()
        {
            _databaseMock = new Mock<IDatabase>();
            _emailServiceMock = new Mock<IEmailService>();
            _processor = new OrderProcessor(_databaseMock.Object, _emailServiceMock.Object);
        }

        [Fact]
        public void ProcessOrder_NullOrder_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _processor.ProcessOrder(null));
        }

        [Fact]
        public void ProcessOrder_TotalAmountZero_ReturnsFalse()
        {
            var order = new Order { TotalAmount = 0 };

            var result = _processor.ProcessOrder(order);

            Assert.False(result);
            _databaseMock.Verify(db => db.Save(It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_TotalAmountNegative_ReturnsFalse()
        {
            var order = new Order { TotalAmount = -50 };

            var result = _processor.ProcessOrder(order);

            Assert.False(result);
            _databaseMock.Verify(db => db.Save(It.IsAny<Order>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseDisconnected_ConnectsBeforeSave()
        {
            var order = new Order { TotalAmount = 150 };
            _databaseMock.Setup(db => db.IsConnected).Returns(false);

            var result = _processor.ProcessOrder(order);

            _databaseMock.Verify(db => db.Connect(), Times.Once);
            _databaseMock.Verify(db => db.Save(order), Times.Once);
            Assert.True(result);
        }

        [Fact]
        public void ProcessOrder_TotalAmountGreaterThan100_SendsEmailAndSetsProcessed()
        {
            var order = new Order
            {
                Id = 1,
                CustomerEmail = "test@test.com",
                TotalAmount = 150,
                IsProcessed = false
            };
            _databaseMock.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            Assert.True(result);
            Assert.True(order.IsProcessed);
            _emailServiceMock.Verify(
                e => e.SendOrderConfirmation("test@test.com", 1),
                Times.Once);
        }

        [Fact]
        public void ProcessOrder_TotalAmountLessThan100_DoesNotSendEmail()
        {
            var order = new Order { TotalAmount = 50 };
            _databaseMock.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            Assert.True(result);
            _emailServiceMock.Verify(
                e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()),
                Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseThrowsException_ReturnsFalse()
        {
            var order = new Order { TotalAmount = 150 };
            _databaseMock.Setup(db => db.IsConnected).Returns(true);
            _databaseMock.Setup(db => db.Save(It.IsAny<Order>()))
                        .Throws(new Exception("DB ошибка"));

            var result = _processor.ProcessOrder(order);

            Assert.False(result);
        }

        [Fact]
        public void ProcessOrder_WhenEmailServiceThrowsException_StillReturnsTrue()
        {
            var order = new Order
            {
                Id = 2,
                CustomerEmail = "test@test.com",
                TotalAmount = 150
            };
            _databaseMock.Setup(db => db.IsConnected).Returns(true);
            _emailServiceMock.Setup(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()))
                            .Throws(new Exception("Ошибка почты"));

            var result = _processor.ProcessOrder(order);

            Assert.True(result);
        }

        [Fact]
        public void ProcessOrder_OrderAlreadyProcessed_DoesNotProcessAgain()
        {
            var order = new Order
            {
                TotalAmount = 150,
                IsProcessed = true
            };
            _databaseMock.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            Assert.True(result);
            _databaseMock.Verify(db => db.Save(It.IsAny<Order>()), Times.Never);
            _emailServiceMock.Verify(
                e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()),
                Times.Never);
        }
    }
}
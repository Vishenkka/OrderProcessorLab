using NUnit.Framework;
using Moq;
using OrderProcessor.Core;

namespace OrderProcessor.Tests
{
    [TestFixture]
    public class OrderProcessorTests
    {
        private Mock<IDatabase> _mockDatabase;
        private Mock<IEmailService> _mockEmailService;
        private Core.OrderProcessor _processor;

        [SetUp]
        public void Setup()
        {
            _mockDatabase = new Mock<IDatabase>();
            _mockEmailService = new Mock<IEmailService>();
            _processor = new Core.OrderProcessor(_mockDatabase.Object, _mockEmailService.Object);
        }

        [Test]
        public void ProcessOrder_NullOrder_ThrowsArgumentNullException()
        {
            Assert.That(() => _processor.ProcessOrder(null), Throws.ArgumentNullException);
        }

        [Test]
        public void ProcessOrder_ZeroTotalAmount_ReturnsFalse()
        {
            var order = new Order { Id = 1, TotalAmount = 0, CustomerEmail = "test@test.com" };
            
            var result = _processor.ProcessOrder(order);
            
            Assert.That(result, Is.False);
        }

        [Test]
        public void ProcessOrder_NegativeTotalAmount_ReturnsFalse()
        {
            var order = new Order { Id = 1, TotalAmount = -10, CustomerEmail = "test@test.com" };
            
            var result = _processor.ProcessOrder(order);
            
            Assert.That(result, Is.False);
        }

        [Test]
        public void ProcessOrder_ValidOrderWithAmountLessThan100_NoEmailSent()
        {
            var order = new Order { Id = 1, TotalAmount = 50, CustomerEmail = "test@test.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            Assert.That(result, Is.True);
            _mockEmailService.Verify(
                es => es.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), 
                Times.Never);
        }

        [Test]
        public void ProcessOrder_ValidOrderWithAmountGreaterThan100_EmailSent()
        {
            var order = new Order { Id = 1, TotalAmount = 150, CustomerEmail = "test@test.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            Assert.That(result, Is.True);
            _mockEmailService.Verify(
                es => es.SendOrderConfirmation(order.CustomerEmail, order.Id), 
                Times.Once);
        }

        [Test]
        public void ProcessOrder_TotalAmountExactly100_NoEmailSent()
        {
            var order = new Order { Id = 1, TotalAmount = 100, CustomerEmail = "test@test.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            Assert.That(result, Is.True);
            _mockEmailService.Verify(
                es => es.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), 
                Times.Never);
        }

        [Test]
        public void ProcessOrder_WhenDatabaseNotConnected_CallsConnect()
        {
            var order = new Order { Id = 1, TotalAmount = 50, CustomerEmail = "test@test.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(false);

            var result = _processor.ProcessOrder(order);

            _mockDatabase.Verify(db => db.Connect(), Times.Once);
        }

        [Test]
        public void ProcessOrder_WhenDatabaseAlreadyConnected_DoesNotCallConnect()
        {
            var order = new Order { Id = 1, TotalAmount = 50, CustomerEmail = "test@test.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            _mockDatabase.Verify(db => db.Connect(), Times.Never);
        }

        [Test]
        public void ProcessOrder_DatabaseThrowsException_ReturnsFalse()
        {
            var order = new Order { Id = 1, TotalAmount = 50, CustomerEmail = "test@test.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);
            _mockDatabase.Setup(db => db.Save(It.IsAny<Order>())).Throws(new Exception("Database error"));

            var result = _processor.ProcessOrder(order);

            Assert.That(result, Is.False);
        }

        [Test]
        public void ProcessOrder_DatabaseThrowsException_NoEmailSent()
        {
            var order = new Order { Id = 1, TotalAmount = 150, CustomerEmail = "test@test.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);
            _mockDatabase.Setup(db => db.Save(It.IsAny<Order>())).Throws(new Exception("Database error"));

            var result = _processor.ProcessOrder(order);

            _mockEmailService.Verify(
                es => es.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), 
                Times.Never);
        }

        [Test]
        public void ProcessOrder_ValidOrder_SetsProcessedFlagToTrue()
        {
            var order = new Order { Id = 1, TotalAmount = 50, CustomerEmail = "test@test.com", IsProcessed = false };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            Assert.That(order.IsProcessed, Is.True);
        }

        [Test]
        public void ProcessOrder_SaveOrder_CalledWithCorrectOrder()
        {
            var order = new Order { Id = 1, TotalAmount = 50, CustomerEmail = "test@test.com" };
            _mockDatabase.Setup(db => db.IsConnected).Returns(true);

            var result = _processor.ProcessOrder(order);

            _mockDatabase.Verify(db => db.Save(order), Times.Once);
        }
        
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LegacyCode
{
    public class OrderProcessor
    {
        private readonly IDatabase _database;
        private readonly IEmailService _emailService;

        public OrderProcessor(IDatabase database, IEmailService emailService)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        }

        public bool ProcessOrder(Order order)
        {
       
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            if (order.TotalAmount <= 0)
                return false;

            if (order.IsProcessed)
                return true; 

            EnsureDatabaseConnected();

            try
            {
                _database.Save(order);

               
                TrySendConfirmationEmail(order);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обработки заказа: {ex.Message}");
                return false;
            }
        }

        private void EnsureDatabaseConnected()
        {
            try
            {
                if (!_database.IsConnected)
                    _database.Connect();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Не удалось подключиться к базе данных.", ex);
            }
        }

        private void TrySendConfirmationEmail(Order order)
        {
            try
            {
                if (order.TotalAmount > 100)
                {
                    if (string.IsNullOrWhiteSpace(order.CustomerEmail))
                    {
                        Console.WriteLine($"У заказа {order.Id} нет почты, подтверждение не отправлено");
                        order.IsProcessed = true; 
                        return;
                    }

                    _emailService.SendOrderConfirmation(order.CustomerEmail, order.Id);
                    order.IsProcessed = true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Не удалось отправить электронное письмо с подтверждением заказа {order.Id}: {ex.Message}");
                order.IsProcessed = true; 
            }
        }
    }
}
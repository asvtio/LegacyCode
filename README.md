# Практика: Тестирование легаси и рефакторинг

## Описание проекта
Данный проект демонстрирует процесс обратной разработки требований и рефакторинга легаси-кода на примере класса `OrderProcessor`.

## Выполненные задачи

### 1. Анализ исходного кода
В исходном коде класса `OrderProcessor` были выявлены следующие проблемы:
- Пустой catch (Exception) - скрывает ошибки
- Дублирование return true
- Отсутствие проверки на повторную обработку заказа
- Отсутствие проверки email-адреса
- Необработанные исключения email-сервиса
- Магическое число 100 без пояснения

### 2. Написание тестов (Backward Engineering)
Было написано **10 unit-тестов**, документирующих текущее поведение класса:

| № | Название теста | Описание сценария |
|---|----------------|-------------------|
| 1 | ProcessOrder_NullOrder_ThrowsArgumentNullException | Проверка на null |
| 2 | ProcessOrder_TotalAmountZero_ReturnsFalse | Сумма = 0 |
| 3 | ProcessOrder_TotalAmountNegative_ReturnsFalse | Отрицательная сумма |
| 4 | ProcessOrder_WhenDatabaseDisconnected_ConnectsBeforeSave | Подключение к БД |
| 5 | ProcessOrder_TotalAmountGreaterThan100_SendsEmailAndSetsProcessed | Отправка email > 100 |
| 6 | ProcessOrder_TotalAmountLessThan100_DoesNotSendEmail | Без email ≤ 100 |
| 7 | ProcessOrder_WhenDatabaseThrowsException_ReturnsFalse | Ошибка БД |
| 8 | ProcessOrder_WhenEmailServiceThrowsException_StillReturnsTrue | Ошибка email |
| 9 | ProcessOrder_OrderAlreadyProcessed_DoesNotProcessAgain | Повторная обработка |
| 10 | ProcessOrder_OrderWithMissingCustomerEmail_HandlesGracefully | Email отсутствует |

### 3. Рефакторинг
После того как тесты были написаны, проведен рефакторинг кода:

#### Было (до рефакторинга):
```csharp
public bool ProcessOrder(Order order)
{
    if (order == null) throw new ArgumentNullException(nameof(order));
    if (order.TotalAmount <= 0) return false;
    if (!_database.IsConnected)
        _database.Connect();
    try
    {
        _database.Save(order);
        if (order.TotalAmount > 100)
        {
            _emailService.SendOrderConfirmation(order.CustomerEmail, order.Id);
            order.IsProcessed = true;
            return true;
        }
        return true;
    }
    catch (Exception)
    {
        return false;
    }
}
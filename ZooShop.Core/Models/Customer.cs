using System.Text.RegularExpressions;
using ZooShop.Core.Exceptions;

namespace ZooShop.Core.Models;

/// <summary>Покупець. Дані вводяться під час покупки і перевіряються тут.</summary>
public class Customer
{
    public string FullName { get; }
    public string Phone { get; }

    public Customer(string fullName, string phone)
    {
        fullName = fullName.Trim();
        phone = phone.Trim();

        if (fullName.Length < 3)
            throw new InvalidInputException("Вкажіть ПІБ (мінімум 3 символи).");

        // +380XXXXXXXXX або 0XXXXXXXXX
        if (!Regex.IsMatch(phone, @"^(\+38)?0\d{9}$"))
            throw new InvalidInputException("Некоректний телефон. Приклад: +380671234567");

        FullName = fullName;
        Phone = phone;
    }
}

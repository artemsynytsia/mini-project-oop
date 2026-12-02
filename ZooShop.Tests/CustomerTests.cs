using ZooShop.Core.Exceptions;
using ZooShop.Core.Models;

namespace ZooShop.Tests;

public class CustomerTests
{
    [Theory]
    [InlineData("+380671234567")]
    [InlineData("0671234567")]
    public void ValidPhone_Accepted(string phone)
    {
        Assert.Equal(phone, new Customer("Синиця Артем", phone).Phone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("+38067123456")]     // на одну цифру менше
    [InlineData("067-123-45-67")]
    public void InvalidPhone_Throws(string phone)
    {
        Assert.Throws<InvalidInputException>(() => new Customer("Синиця Артем", phone));
    }

    [Fact]
    public void TooShortName_Throws()
    {
        Assert.Throws<InvalidInputException>(() => new Customer("Ан", "0671234567"));
    }
}

using Base.Contracts.Message;
using Base.Message.RabbitMQ;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class ExchangePublisherTests
{
    private static readonly RabbitMqOptions Options = new()
    {
        Host = "localhost",
        Username = "user",
        Password = "password",
        Exchange = "notification-hub.commands"
    };

    private static ServiceProvider Services(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection()
            .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        configure(services);
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task KeyedPublishersUseTheirOwnExchange()
    {
        await using var provider = Services(services => services
            .AddRabbitMqPublisher(Options)
            .AddRabbitMqExchangePublisher("notification-hub", "notification-hub.commands")
            .AddRabbitMqExchangePublisher("ai-hub", "ai-hub.commands"));

        var notification = Assert.IsType<RabbitMqEventPublisher>(
            provider.GetRequiredKeyedService<IBaseEventPublisher>("notification-hub"));
        var ai = Assert.IsType<RabbitMqEventPublisher>(provider.GetRequiredKeyedService<IBaseEventPublisher>("ai-hub"));
        var unkeyed = Assert.IsType<RabbitMqEventPublisher>(provider.GetRequiredService<IBaseEventPublisher>());

        Assert.Equal("notification-hub.commands", notification.Exchange);
        Assert.Equal("ai-hub.commands", ai.Exchange);
        Assert.Equal(Options.Exchange, unkeyed.Exchange);
        Assert.NotSame(notification, ai);
    }

    [Fact]
    public async Task KeyedPublishersShareOneConnectionManager()
    {
        await using var provider = Services(services => services
            .AddRabbitMq(Options)
            .AddRabbitMqExchangePublisher("notification-hub", "notification-hub.commands")
            .AddRabbitMqExchangePublisher("ai-hub", "ai-hub.commands"));

        Assert.Single(provider.GetServices<RabbitMqConnectionManager>());
    }

    [Theory]
    [InlineData("", "ai-hub.commands")]
    [InlineData("ai-hub", " ")]
    public void RejectsMissingKeyOrExchange(string serviceKey, string exchange)
    {
        Assert.Throws<ArgumentException>(() =>
            new ServiceCollection().AddRabbitMqExchangePublisher(serviceKey, exchange));
    }
}

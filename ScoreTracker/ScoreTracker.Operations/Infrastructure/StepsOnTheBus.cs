using MassTransit;
using ScoreTracker.Operations.Application;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed class StepsOnTheBus(RunLog log) : IConsumerConfigurationObserver
{
    private const string RunHeader = "MT-ScoreTracker-Run";

    private readonly Dictionary<string, int> _consumers = new();
    private object? _consumer;

    public void ConsumerConfigured<TConsumer>(IConsumerConfigurator<TConsumer> configurator) where TConsumer : class
    {
        _consumer = configurator;
    }

    public void ConsumerMessageConfigured<TConsumer, TMessage>(IConsumerMessageConfigurator<TConsumer, TMessage> configurator)
        where TConsumer : class where TMessage : class
    {
        var message = MessageUrn.ForTypeString<TMessage>();
        _consumers[message] = _consumers.GetValueOrDefault(message) + 1;
        ((IConsumerConfigurator<TConsumer>)_consumer!).Message<TMessage>(pipe =>
            pipe.UseFilter(new StepFilter<TMessage>(log, typeof(TConsumer).FullName!)));
    }

    public void Join(PublishContext context)
    {
        if (log.Expect(context.SupportedMessageTypes.Sum(message => _consumers.GetValueOrDefault(message))) is { } run) context.Headers.Set(RunHeader, run);
    }

    private sealed class StepFilter<TMessage>(RunLog log, string consumer) : IFilter<ConsumeContext<TMessage>> where TMessage : class
    {
        public Task Send(ConsumeContext<TMessage> context, IPipe<ConsumeContext<TMessage>> next)
        {
            return log.Do(log.StepOf(context.Headers.Get<Guid>(RunHeader), consumer), () => next.Send(context), context.CancellationToken);
        }

        public void Probe(ProbeContext context)
        {
        }
    }
}

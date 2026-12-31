namespace Quenee.ConsoleApp.Commands.Abstract
{
    public interface ICommand<TRequest, TResponse> : ICommandInfo
        where TRequest: CommandRequestBase
        where TResponse: CommandResponseBase
    {
        TResponse Execute(TRequest request);
    }
}

#region Purpose
// Raised when an EVM JSON-RPC call returns an error object or a response the reader cannot use.
#endregion

namespace TimeWarp.X402;

public sealed class EvmRpcException : Exception
{
  public EvmRpcException()
  {
  }

  public EvmRpcException(string message)
    : base(message)
  {
  }

  public EvmRpcException(string message, Exception innerException)
    : base(message, innerException)
  {
  }
}

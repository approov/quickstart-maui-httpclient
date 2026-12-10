// Stand-ins with the names of the Approov service layer's exceptions, so the tests can check the mapping
// without the service layer. Outcome matches them by namespace and class name.
namespace Approov;

public class ApproovException : Exception
{
    public ApproovException(string message) : base(message) { }
}

public class NetworkingErrorException : ApproovException
{
    public NetworkingErrorException(string message) : base(message) { }
}

public class PinningErrorException : ApproovException
{
    public PinningErrorException(string message) : base(message) { }
}

public class PermanentException : ApproovException
{
    public PermanentException(string message) : base(message) { }
}

public class RejectionException : ApproovException
{
    public string ARC { get; }
    public string RejectionReasons { get; }

    public RejectionException(string message, string arc = "", string rejectionReasons = "") : base(message)
    {
        ARC = arc;
        RejectionReasons = rejectionReasons;
    }
}

/// <summary>Stands in for ApproovHttpClient: only its name matters for the pinning card.</summary>
public class ApproovHttpClient : HttpClient
{
    public ApproovHttpClient(HttpMessageHandler handler) : base(handler) { }
}

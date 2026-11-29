using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ClaimFlow.Api;

/// <summary>
/// Sets the OpenAPI document's server URL to the origin of the request that fetched the document,
/// so interactive clients (Scalar, Swagger UI) call the API on the correct host and port.
/// </summary>
public class RequestServerDocumentFilter : IDocumentFilter
{
    private readonly IHttpContextAccessor _accessor;

    public RequestServerDocumentFilter(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        var request = _accessor.HttpContext?.Request;
        if (request is null)
        {
            return;
        }

        swaggerDoc.Servers = new List<OpenApiServer>
        {
            new() { Url = $"{request.Scheme}://{request.Host}{request.PathBase}" }
        };
    }
}

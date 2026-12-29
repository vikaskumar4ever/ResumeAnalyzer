using Microsoft.AspNetCore.Mvc;
using ResumeAnalyzer.Application;

namespace ResumeAnalyzer.WebApi.Controllers;

[ApiController]
[Route("api")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AnalysisController(AnalyzeResume analyze) : ControllerBase
{
    [HttpGet("status")]
    public ActionResult<StatusResponse> Status() => Ok(new StatusResponse(analyze.FeedbackAvailable));

    [HttpPost("analyze")]
    [Consumes("application/json")]
    [ProducesResponseType<AnalysisResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<InputError>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AnalysisResult>> Analyze([FromBody] AnalysisRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await analyze.ExecuteAsync(request.Resume, request.JobDescription,
                request.UseAzure, cancellationToken);
            return Ok(result);
        }
        catch (InvalidAnalysisInputException error)
        {
            return BadRequest(new InputError(error.Message));
        }
    }
}

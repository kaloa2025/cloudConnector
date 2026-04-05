namespace cloudConnector.Controllers;

using cloudConnector.DTOs;
using cloudConnector.Services;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class GitHubController : ControllerBase
{
    private readonly IGitHubService _gitHubService;
    private readonly ILogger<GitHubController> _logger;

    public GitHubController(IGitHubService gitHubService, ILogger<GitHubController> logger)
    {
        _gitHubService = gitHubService;
        _logger = logger;
    }

    [HttpGet("auth/check")]
    public async Task<IActionResult> CheckAuthentication()
    {
        try
        {
            _logger.LogInformation("Checking authentication status");
            var user = await _gitHubService.GetAuthenticatedUserAsync();
            return Ok(user);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Authentication check failed");
            return Unauthorized(new { authenticated = false, message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking authentication");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { authenticated = false, message = "Failed to check authentication", details = ex.Message });
        }
    }

    [HttpGet("repos/user/{username}")]
    public async Task<IActionResult> GetUserRepositories(string username)
    {
        try
        {
            _logger.LogInformation("Request to fetch repositories for user: {Username}", username);
            var repositories = await _gitHubService.GetUserRepositoriesAsync(username);
            return Ok(repositories);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument provided");
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Operation failed");
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error fetching repositories");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "An unexpected error occurred", details = ex.Message });
        }
    }

    [HttpGet("repos/org/{organizationName}")]
    public async Task<IActionResult> GetOrganizationRepositories(string organizationName)
    {
        try
        {
            _logger.LogInformation("Request to fetch repositories for organization: {OrgName}", organizationName);
            var repositories = await _gitHubService.GetOrganizationRepositoriesAsync(organizationName);
            return Ok(repositories);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument provided");
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Operation failed");
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error fetching repositories");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "An unexpected error occurred", details = ex.Message });
        }
    }

    [HttpGet("issues/{owner}/{repositoryName}")]
    public async Task<IActionResult> GetRepositoryIssues(string owner, string repositoryName, [FromQuery] string state = "open")
    {
        try
        {
            _logger.LogInformation("Request to fetch issues from {Owner}/{Repo} with state: {State}", owner, repositoryName, state);
            var issues = await _gitHubService.GetRepositoryIssuesAsync(owner, repositoryName, state);
            return Ok(issues);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument provided");
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Operation failed");
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error fetching issues");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "An unexpected error occurred", details = ex.Message });
        }
    }

    [HttpPost("issues/{owner}/{repositoryName}")]
    public async Task<IActionResult> CreateIssue(string owner, string repositoryName, [FromBody] CreateIssueRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(repositoryName))
            {
                return BadRequest(new { message = "Owner and repository name are required" });
            }

            if (request == null || string.IsNullOrWhiteSpace(request.Title))
            {
                return BadRequest(new { message = "Title is required" });
            }

            _logger.LogInformation("Request to create issue in {Owner}/{Repo} with title: {Title}", owner, repositoryName, request.Title);
            var issue = await _gitHubService.CreateIssueAsync(owner, repositoryName, request.Title, request.Body ?? string.Empty);
            return CreatedAtAction(nameof(GetRepositoryIssues), 
                new { owner, repositoryName }, 
                issue);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument provided");
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Not authorized"))
        {
            _logger.LogWarning(ex, "Authorization failed - token doesn't have required permissions");
            return Unauthorized(new { 
                message = ex.Message,
                hint = "Ensure your GitHub token has 'repo' scope to create issues",
                documentation = "https://docs.github.com/en/rest/issues/issues#create-an-issue"
            });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            _logger.LogWarning(ex, "Repository not found");
            return NotFound(new { 
                message = ex.Message,
                hint = "Check that the repository owner and name are correct"
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Operation failed: {Message}", ex.Message);
            return StatusCode(StatusCodes.Status400BadRequest, new { 
                message = ex.Message,
                details = ex.InnerException?.Message
            });
        }
        catch (Exception ex) when (ex.Message.Contains("Resource not accessible"))
        {
            _logger.LogWarning(ex, "Token does not have permission to create issues in {Owner}/{Repo}", owner, repositoryName);
            return StatusCode(StatusCodes.Status403Forbidden, new {
                message = "Token does not have permission to create issues",
                error = "Resource not accessible by personal access token",
                hint = "Your GitHub token needs 'repo' scope. Create a new token at: https://github.com/settings/personal-access-tokens/new with 'repo' and 'user' scopes selected.",
                documentation = "https://docs.github.com/en/rest/issues/issues#create-an-issue",
                repositoryAttempted = $"{owner}/{repositoryName}",
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating issue in {Owner}/{Repo}: {Exception}", owner, repositoryName, ex.Message);
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { 
                    message = "Failed to create issue",
                    error = ex.Message,
                    innerError = ex.InnerException?.Message,
                    timestamp = DateTime.UtcNow
                });
        }
    }
}

public class CreateIssueRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }
}

namespace cloudConnector.Services;

using cloudConnector.DTOs;
using Octokit;

public class GitHubService : IGitHubService
{
    private readonly GitHubClient _gitHubClient;
    private readonly ILogger<GitHubService> _logger;

    public GitHubService(IConfiguration configuration, ILogger<GitHubService> logger)
    {
        _logger = logger;
        var token = configuration["GitHub:Token"];

        if (string.IsNullOrEmpty(token))
        {
            _logger.LogWarning("GitHub token is not configured. Some operations may fail.");
        }

        var credentials = new Credentials(token);
        _gitHubClient = new GitHubClient(new ProductHeaderValue("CloudConnector"))
        {
            Credentials = credentials
        };
    }

    public async Task<List<RepositoryDto>> GetUserRepositoriesAsync(string username)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new ArgumentException("Username cannot be empty", nameof(username));
            }

            _logger.LogInformation("Fetching repositories for user: {Username}", username);
            var repositories = await _gitHubClient.Repository.GetAllForUser(username);

            var result = repositories.Select(repo => new RepositoryDto(
                repo.Id,
                repo.Name,
                repo.FullName,
                repo.HtmlUrl,
                repo.Description,
                repo.Private,
                repo.HasIssues,
                repo.StargazersCount,
                repo.ForksCount
            )).ToList();

            _logger.LogInformation("Successfully fetched {Count} repositories for user: {Username}", result.Count, username);
            return result;
        }
        catch (NotFoundException ex)
        {
            _logger.LogError("User not found: {Username}", username);
            throw new InvalidOperationException($"User '{username}' not found on GitHub.", ex);
        }
        catch (AuthorizationException ex)
        {
            _logger.LogError("Authorization failed: {Message}", ex.Message);
            throw new InvalidOperationException("GitHub authentication failed. Please check your token.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching repositories for user: {Username}", username);
            throw;
        }
    }

    public async Task<List<RepositoryDto>> GetOrganizationRepositoriesAsync(string organizationName)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(organizationName))
            {
                throw new ArgumentException("Organization name cannot be empty", nameof(organizationName));
            }

            _logger.LogInformation("Fetching repositories for organization: {OrgName}", organizationName);
            var repositories = await _gitHubClient.Repository.GetAllForOrg(organizationName);

            var result = repositories.Select(repo => new RepositoryDto(
                repo.Id,
                repo.Name,
                repo.FullName,
                repo.HtmlUrl,
                repo.Description,
                repo.Private,
                repo.HasIssues,
                repo.StargazersCount,
                repo.ForksCount
            )).ToList();

            _logger.LogInformation("Successfully fetched {Count} repositories for organization: {OrgName}", result.Count, organizationName);
            return result;
        }
        catch (NotFoundException ex)
        {
            _logger.LogError("Organization not found: {OrgName}", organizationName);
            throw new InvalidOperationException($"Organization '{organizationName}' not found on GitHub.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching repositories for organization: {OrgName}", organizationName);
            throw;
        }
    }

    public async Task<List<IssueDto>> GetRepositoryIssuesAsync(string owner, string repositoryName, string state = "open")
    {
        try
        {
            if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(repositoryName))
            {
                throw new ArgumentException("Owner and repository name cannot be empty");
            }

            _logger.LogInformation("Fetching issues for repository: {Owner}/{Repo} with state: {State}", owner, repositoryName, state);

            var issueRequest = new RepositoryIssueRequest
            {
                State = state.ToLower() == "all" ? ItemStateFilter.All : (state.ToLower() == "closed" ? ItemStateFilter.Closed : ItemStateFilter.Open)
            };

            var issues = await _gitHubClient.Issue.GetAllForRepository(owner, repositoryName, issueRequest);

            var result = issues.Select(issue => new IssueDto(
                issue.Id,
                issue.Number,
                issue.Title,
                issue.HtmlUrl,
                issue.State.StringValue,
                issue.Body,
                issue.CreatedAt.UtcDateTime.ToString("O"),
                issue.UpdatedAt?.UtcDateTime.ToString("O") ?? string.Empty,
                issue.User.Login
            )).ToList();

            _logger.LogInformation("Successfully fetched {Count} issues for repository: {Owner}/{Repo}", result.Count, owner, repositoryName);
            return result;
        }
        catch (NotFoundException ex)
        {
            _logger.LogError("Repository not found: {Owner}/{Repo}", owner, repositoryName);
            throw new InvalidOperationException($"Repository '{owner}/{repositoryName}' not found on GitHub.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching issues for repository: {Owner}/{Repo}", owner, repositoryName);
            throw;
        }
    }

    public async Task<IssueDto> CreateIssueAsync(string owner, string repositoryName, string title, string body)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(repositoryName))
            {
                throw new ArgumentException("Owner and repository name cannot be empty");
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                throw new ArgumentException("Title cannot be empty", nameof(title));
            }

            _logger.LogInformation("Creating issue in repository: {Owner}/{Repo} with title: {Title}", owner, repositoryName, title);

            var newIssue = new NewIssue(title)
            {
                Body = body
            };

            var createdIssue = await _gitHubClient.Issue.Create(owner, repositoryName, newIssue);

            var result = new IssueDto(
                createdIssue.Id,
                createdIssue.Number,
                createdIssue.Title,
                createdIssue.HtmlUrl,
                createdIssue.State.StringValue,
                createdIssue.Body,
                createdIssue.CreatedAt.UtcDateTime.ToString("O"),
                createdIssue.UpdatedAt?.UtcDateTime.ToString("O") ?? string.Empty,
                createdIssue.User.Login
            );

            _logger.LogInformation("Successfully created issue #{IssueNumber} in repository: {Owner}/{Repo}", result.Number, owner, repositoryName);
            return result;
        }
        catch (NotFoundException ex)
        {
            _logger.LogError("Repository not found: {Owner}/{Repo}", owner, repositoryName);
            throw new InvalidOperationException($"Repository '{owner}/{repositoryName}' not found on GitHub.", ex);
        }
        catch (AuthorizationException ex)
        {
            _logger.LogError("Not authorized to create issue: {Message}", ex.Message);
            throw new InvalidOperationException("Not authorized to create issues. Please check your token permissions.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating issue in repository: {Owner}/{Repo}", owner, repositoryName);
            throw;
        }
    }

    public async Task<object> GetAuthenticatedUserAsync()
    {
        try
        {
            _logger.LogInformation("Checking authenticated user");
            var user = await _gitHubClient.User.Current();

            _logger.LogInformation("Successfully retrieved authenticated user: {Login}", user.Login);
            return new
            {
                authenticated = true,
                login = user.Login,
                name = user.Name,
                company = user.Company,
                location = user.Location,
                bio = user.Bio,
                publicRepos = user.PublicRepos,
                followers = user.Followers,
                following = user.Following,
                createdAt = user.CreatedAt,
                updatedAt = user.UpdatedAt
            };
        }
        catch (AuthorizationException ex)
        {
            _logger.LogWarning("Authentication failed or token is invalid: {Message}", ex.Message);
            throw new InvalidOperationException("GitHub authentication failed. Please check your token.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving authenticated user");
            throw;
        }
    }
}

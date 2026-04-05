namespace cloudConnector.Services;

using cloudConnector.DTOs;

public interface IGitHubService
{
    Task<List<RepositoryDto>> GetUserRepositoriesAsync(string username);
    Task<List<RepositoryDto>> GetOrganizationRepositoriesAsync(string organizationName);
    Task<List<IssueDto>> GetRepositoryIssuesAsync(string owner, string repositoryName, string state = "open");
    Task<IssueDto> CreateIssueAsync(string owner, string repositoryName, string title, string body);
    Task<object> GetAuthenticatedUserAsync();
}

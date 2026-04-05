namespace cloudConnector.DTOs;

public record RepositoryDto(
    long Id,
    string Name,
    string FullName,
    string Url,
    string Description,
    bool IsPrivate,
    bool HasIssues,
    int StargazersCount,
    int ForksCount
);

namespace cloudConnector.DTOs;

public record IssueDto(
    long Id,
    int Number,
    string Title,
    string Url,
    string State,
    string Body,
    string CreatedAt,
    string UpdatedAt,
    string UserLogin
);

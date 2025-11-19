# Engineering Guidelines

## Code Review Standards

### Pull Request Requirements
- **Size**: PRs should be < 400 lines of code
- **Testing**: Minimum 80% code coverage
- **Documentation**: Update README if behavior changes
- **Reviewers**: Minimum 2 approvals required

### Review Timeline
- Small PRs (< 100 lines): 4 hours
- Medium PRs (100-400 lines): 24 hours
- Large PRs (> 400 lines): Should be split

## Tech Stack

### Backend
- **Language**: .NET 8 / C#
- **API Framework**: ASP.NET Core
- **Database**: PostgreSQL 15
- **ORM**: Entity Framework Core

### Frontend
- **Framework**: React 18
- **State Management**: Redux Toolkit
- **Styling**: Tailwind CSS
- **Build Tool**: Vite

### DevOps
- **CI/CD**: GitHub Actions
- **Cloud**: Azure
- **Monitoring**: Application Insights
- **Logging**: Serilog

## Development Workflow

1. **Feature Branch**: Create from `main`
2. **Development**: Follow TDD practices
3. **Testing**: Run full test suite locally
4. **PR**: Submit with detailed description
5. **Review**: Address feedback
6. **Merge**: Squash and merge to `main`
7. **Deploy**: Automatic to staging

## Coding Standards

### Naming Conventions
- Classes: `PascalCase`
- Methods: `PascalCase`
- Variables: `camelCase`
- Constants: `UPPER_SNAKE_CASE`

### Architecture
- Follow Clean Architecture principles
- Dependency injection for all services
- Interface segregation
- Single Responsibility Principle

## Testing Strategy

### Unit Tests
- Test individual components in isolation
- Mock external dependencies
- Arrange-Act-Assert pattern

### Integration Tests
- Test API endpoints end-to-end
- Use test database
- Clean up after each test

### Performance Tests
- Load testing for critical endpoints
- Response time < 200ms target
- Memory leak detection

## Security Guidelines

### Authentication
- OAuth 2.0 for external APIs
- JWT tokens with 15-minute expiry
- Refresh tokens valid for 7 days

### Data Protection
- Encrypt sensitive data at rest
- Use HTTPS for all communications
- Regular security audits

### Access Control
- Role-based access control (RBAC)
- Principle of least privilege
- Audit logs for sensitive operations

## On-Call Rotation

### Schedule
- Week-long rotations
- Primary and secondary on-call
- Handoff meetings every Monday

### Responsibilities
- Respond to incidents < 15 minutes
- Create post-mortems for outages
- Update runbooks

## Resources

- **Wiki**: https://wiki.acme.com/engineering
- **Slack**: #engineering-team
- **Support**: engineering@acme.com

using SecureUserManagement.Application.Abstractions;
using SecureUserManagement.Application.DTOs;
using SecureUserManagement.Application.Services;
using SecureUserManagement.Domain.Entities;
using SecureUserManagement.Domain.Enums;
using SecureUserManagement.Domain.Repositories;
using Xunit;

namespace SecureUserManagement.UnitTests;

public sealed class UserServiceTests
{
    [Fact]
    public async Task CreateAsync_DefaultsToViewerRole()
    {
        var users = new FakeUsers();
        var roles = new FakeRoles();
        var events = new FakeEvents();
        var service = new UserService(
            users,
            roles,
            new FakeRefresh(),
            events,
            new FakeUow(),
            new FakeHasher(),
            new FakeContext()
        );
        var result = await service.CreateAsync(
            new CreateUserRequest("new@example.test", "VeryStrongPassword!", "New", "User", null)
        );
        Assert.Contains("Viewer", result.Roles);
        Assert.Equal("new@example.test", result.Email);
        Assert.Contains(
            events.Data,
            x => x.EventType == AuthEventType.UserRegistered && x.UserId == result.Id
        );
    }

    private sealed class FakeUsers : IUserRepository
    {
        public List<User> Data { get; } = [];

        public Task AddAsync(User u, CancellationToken ct = default)
        {
            Data.Add(u);
            return Task.CompletedTask;
        }

        public Task<bool> EmailExistsAsync(string e, CancellationToken ct = default) =>
            Task.FromResult(Data.Any(x => x.Email == e));

        public Task<User?> GetByEmailAsync(string e, CancellationToken ct = default) =>
            Task.FromResult(Data.FirstOrDefault(x => x.Email == e));

        public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Data.FirstOrDefault(x => x.Id == id));

        public Task<(IReadOnlyList<User> Items, int Total)> SearchAsync(
            int p,
            int ps,
            string? s,
            RoleName? r,
            bool? a,
            CancellationToken ct = default
        ) => Task.FromResult(((IReadOnlyList<User>)Data, Data.Count));
    }

    private sealed class FakeRoles : IRoleRepository
    {
        private readonly List<Role> _roles = Enum.GetValues<RoleName>()
            .Select(x => new Role { Name = x })
            .ToList();

        public Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult((IReadOnlyList<Role>)_roles);

        public Task<Role?> GetByNameAsync(RoleName n, CancellationToken ct = default) =>
            Task.FromResult(_roles.FirstOrDefault(x => x.Name == n));
    }

    private sealed class FakeRefresh : IRefreshTokenRepository
    {
        public Task AddAsync(RefreshToken t, CancellationToken ct = default) => Task.CompletedTask;

        public Task<RefreshToken?> GetByHashAsync(string h, CancellationToken ct = default) =>
            Task.FromResult<RefreshToken?>(null);

        public Task RevokeAllForUserAsync(Guid id, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeEvents : IAuthenticationEventRepository
    {
        public List<AuthenticationEvent> Data { get; } = [];

        public Task AddAsync(AuthenticationEvent e, CancellationToken ct = default)
        {
            Data.Add(e);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AuthenticationEvent>> GetRecentAsync(
            int t,
            CancellationToken ct = default
        ) =>
            Task.FromResult((IReadOnlyList<AuthenticationEvent>)Array.Empty<AuthenticationEvent>());
    }

    private sealed class FakeUow : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string p) => "HASH:" + p;

        public bool Verify(string h, string p) => h == "HASH:" + p;
    }

    private sealed class FakeContext : IAuthContext
    {
        public string? IpAddress => "127.0.0.1";
    }
}

using LabSphere.Application.Common;
using LabSphere.Application.Interfaces;
using LabSphere.Application.Repositories;
using LabSphere.Application.Services;
using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using Xunit;

namespace LabSphere.UnitTests.Services;

public class TenantAccessServiceTests
{
    [Theory]
    [InlineData(OrganizationRole.OrganizationAdmin, true)]
    [InlineData(OrganizationRole.LabManager, true)]
    [InlineData(OrganizationRole.Researcher, false)]
    [InlineData(OrganizationRole.Student, false)]
    public async Task ManagementAccess_ChecksRole(
        OrganizationRole role,
        bool expected)
    {
        // Arrange

        var organizationId = Guid.NewGuid();

        var member = new OrganizationMember(
            organizationId,
            "test-user",
            role);

        var currentUser = new FakeCurrentUser("test-user");

        var repository = new FakeMemberRepository(member);

        var service = new TenantAccessService(
            currentUser,
            repository);

        // Act

        var result = await service.CheckAccessAsync(
            organizationId,
            requireManagement: true);

        // Assert

        Assert.Equal(expected, result.IsSuccess);

        if (!expected)
        {
            Assert.Equal(
                ErrorCode.Forbidden,
                result.Error);
        }
    }

    [Fact]
    public async Task DifferentOrganization_AccessDenied()
    {
        var member = new OrganizationMember(
            Guid.NewGuid(),
            "test-user",
            OrganizationRole.LabManager);

        var service = new TenantAccessService(
            new FakeCurrentUser("test-user"),
            new FakeMemberRepository(member));

        var result = await service.CheckAccessAsync(
            Guid.NewGuid());

        Assert.False(result.IsSuccess);

        Assert.Equal(
            ErrorCode.Forbidden,
            result.Error);
    }

    [Fact]
    public async Task UnauthenticatedUser_AccessDenied()
    {
        var service = new TenantAccessService(
            new FakeCurrentUser(null),
            new FakeMemberRepository(null));

        var result = await service.CheckAccessAsync(
            Guid.NewGuid());

        Assert.False(result.IsSuccess);

        Assert.Equal(
            ErrorCode.Unauthenticated,
            result.Error);
    }

    private sealed class FakeCurrentUser
        : ICurrentUserService
    {
        private readonly string? _userId;

        public FakeCurrentUser(string? userId)
        {
            _userId = userId;
        }

        public Task<string?> GetActiveUserIdAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_userId);
        }
    }

    private sealed class FakeMemberRepository
        : IOrganizationMemberRepository
    {
        private readonly OrganizationMember? _member;

        public FakeMemberRepository(
            OrganizationMember? member)
        {
            _member = member;
        }

        public Task<bool> IsActiveMemberAsync(
            Guid organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            bool exists =
                _member is not null &&
                _member.OrganizationId == organizationId &&
                _member.UserId == userId &&
                _member.IsActive;

            return Task.FromResult(exists);
        }

        public Task<OrganizationMember?> GetByUserIdAsync(
            Guid organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            OrganizationMember? member =
                _member?.OrganizationId == organizationId &&
                _member.UserId == userId
                    ? _member
                    : null;

            return Task.FromResult(member);
        }

        public Task<OrganizationMember?> GetByIdAsync(
            Guid organizationId,
            Guid id,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<OrganizationMember>>
            GetPageAsync(
                Guid organizationId,
                int skip = 0,
                int take = 50,
                CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public void Add(
            Guid organizationId,
            OrganizationMember entity)
        {
            throw new NotSupportedException();
        }
    }
}
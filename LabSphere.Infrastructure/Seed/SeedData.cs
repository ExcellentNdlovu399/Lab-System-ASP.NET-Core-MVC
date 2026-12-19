using LabSphere.Domain.Entities;
using LabSphere.Domain.Enums;
using LabSphere.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LabSphere.Infrastructure.Seed;

public static class SeedData
{
    private const string DemoOrganizationName =
        "LabSphere Research Institute (Demo)";

    public static async Task InitializeAsync(
        AppDbContext context,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        // Step 1: Check for the demonstration organization.

        var existingOrganization = await context.Organizations
            .SingleOrDefaultAsync(
                organization =>
                    organization.Name == DemoOrganizationName,
                cancellationToken);

        if (existingOrganization is not null)
        {
            bool hasMembership = await context.OrganizationMembers
                .AnyAsync(member =>
                    member.OrganizationId == existingOrganization.Id &&
                    member.UserId == adminUserId &&
                    member.Role == OrganizationRole.OrganizationAdmin &&
                    member.IsActive,
                    cancellationToken);

            if (!hasMembership)
            {
                throw new InvalidOperationException(
                    "Demo organization already exists without " +
                    "the expected administrator membership.");
            }

            return;
        }

        // Step 2: Create the organization.

        var organization = new Organization(
            DemoOrganizationName,
            OrganizationType.ResearchInstitution);

        organization.UpdateDetails(
            "A demonstration research institute for LabSphere.",
            "research@example.com",
            null,
            null,
            "South Africa",
            "Demonstration Science Campus");

        // Step 3: Create departments.

        var chemistry = new Department(
            organization.Id,
            "Chemistry",
            "Chemical research and analytical sciences.");

        var biology = new Department(
            organization.Id,
            "Biological Sciences",
            "Biological and microbiological research.");

        // Step 4: Create laboratories.

        var organicLab = new Laboratory(
            organization.Id,
            "Organic Chemistry Laboratory",
            "CHEM-ORG-001",
            chemistry.Id);

        organicLab.UpdateDetails(
            "Organic chemistry research.",
            "Science Building A",
            "101",
            30);

        var analyticalLab = new Laboratory(
            organization.Id,
            "Analytical Chemistry Laboratory",
            "CHEM-ANA-001",
            chemistry.Id);

        analyticalLab.UpdateDetails(
            "Chemical analysis and instrumental methods.",
            "Science Building A",
            "102",
            25);

        var physicalLab = new Laboratory(
            organization.Id,
            "Physical Chemistry Laboratory",
            "CHEM-PHY-001",
            chemistry.Id);

        physicalLab.UpdateDetails(
            "Physical and theoretical chemistry research.",
            "Science Building A",
            "103",
            30);

        var inorganicLab = new Laboratory(
            organization.Id,
            "Inorganic Chemistry Laboratory",
            "CHEM-INO-001",
            chemistry.Id);

        inorganicLab.UpdateDetails(
            "Inorganic and coordination chemistry research.",
            "Science Building A",
            "104",
            25);

        var microbiologyLab = new Laboratory(
            organization.Id,
            "Microbiology Laboratory",
            "BIO-MIC-001",
            biology.Id);

        microbiologyLab.UpdateDetails(
            "Microbiological research.",
            "Science Building B",
            "201",
            20);

        // Step 5: Create an organization membership.

        var adminMembership = new OrganizationMember(
            organization.Id,
            adminUserId,
            OrganizationRole.OrganizationAdmin);

        // Step 6: Register the entities with EF Core.

        context.Organizations.Add(organization);

        context.Departments.AddRange(
            chemistry,
            biology);

        context.Laboratories.AddRange(
            organicLab,
            analyticalLab,
            physicalLab,
            inorganicLab,
            microbiologyLab);

        context.OrganizationMembers.Add(
            adminMembership);

        // Step 7: Save all business records.

        await context.SaveChangesAsync(
            cancellationToken);
    }
}
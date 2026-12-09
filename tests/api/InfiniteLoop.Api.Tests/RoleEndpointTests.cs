using System.Net;
using System.Text.Json;
using InfiniteLoop.Api.Persistence;

namespace InfiniteLoop.Api.Tests;

/// <summary>Spec acceptance criteria 7, 8, 9 and 14: role gates, object-level access to units, and the lease-in-effect rule, against a real PostgreSQL.</summary>
public class RoleEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Radu = SeedIds.RaduEmail;
    private const string Mihai = SeedIds.MihaiEmail;
    private const string Ioana = SeedIds.IoanaEmail;
    private const string Ana = SeedIds.AnaEmail;

    private static readonly Guid UnknownUnit = Guid.Parse("018f0000-0000-7000-8000-0000000000ff");

    public static TheoryData<string, string, HttpStatusCode> RoleMatrix => BuildMatrix();

    private static TheoryData<string, string, HttpStatusCode> BuildMatrix()
    {
        const HttpStatusCode ok = HttpStatusCode.OK;
        const HttpStatusCode forbidden = HttpStatusCode.Forbidden;
        const HttpStatusCode notFound = HttpStatusCode.NotFound;

        // Columns: Radu (Administrator), Mihai (Building Manager), Ioana (Technician), Ana (Resident).
        var rows = new (string Path, HttpStatusCode[] Expected)[]
        {
            ("/api/v1/admin/overview", [ok, forbidden, forbidden, forbidden]),
            ("/api/v1/manager/buildings", [forbidden, ok, forbidden, forbidden]),
            ("/api/v1/resident/units", [forbidden, forbidden, forbidden, ok]),
            ("/api/v1/technician/assignments", [forbidden, forbidden, ok, forbidden]),
            ($"/api/v1/units/{SeedIds.Unit4B}", [ok, ok, forbidden, ok]),
            ($"/api/v1/units/{SeedIds.UnitAurora4A}", [ok, ok, forbidden, notFound]),
            ($"/api/v1/units/{SeedIds.UnitMeridian1A}", [ok, ok, forbidden, notFound]),
            ($"/api/v1/units/{UnknownUnit}", [notFound, notFound, forbidden, notFound]),
        };

        var people = new[] { Radu, Mihai, Ioana, Ana };
        var data = new TheoryData<string, string, HttpStatusCode>();
        foreach (var (path, expected) in rows)
        {
            for (var i = 0; i < people.Length; i++)
            {
                data.Add(people[i], path, expected[i]);
            }
        }

        return data;
    }

    private async Task<TestBrowser> SignedInAsync(string email)
    {
        var browser = factory.NewBrowser();
        var response = await browser.SignInAsync(email, TestAccounts.Password);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return browser;
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    [Theory]
    [MemberData(nameof(RoleMatrix))]
    public async Task Each_role_gets_the_expected_answer_from_each_endpoint(string email, string path, HttpStatusCode expected)
    {
        var browser = await SignedInAsync(email);

        var response = await browser.GetAsync(path);

        Assert.Equal(expected, response.StatusCode);
        if (expected != HttpStatusCode.OK)
        {
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.True(problem.RootElement.TryGetProperty("correlationId", out _), "Failures carry a correlation id.");
        }
    }

    [Theory]
    [InlineData("/api/v1/admin/overview")]
    [InlineData("/api/v1/manager/buildings")]
    [InlineData("/api/v1/resident/units")]
    [InlineData("/api/v1/technician/assignments")]
    public async Task Every_role_endpoint_refuses_a_caller_who_is_not_signed_in(string path)
    {
        var response = await factory.NewBrowser().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_unit_endpoint_refuses_a_caller_who_is_not_signed_in()
    {
        var response = await factory.NewBrowser().GetAsync($"/api/v1/units/{SeedIds.Unit4B}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_overview_counts_the_platform()
    {
        var overview = await JsonAsync(await (await SignedInAsync(Radu)).GetAsync("/api/v1/admin/overview"));

        Assert.Equal(2, overview.GetProperty("buildings").GetInt32());
        Assert.Equal(4, overview.GetProperty("units").GetInt32());
        Assert.True(overview.GetProperty("accounts").GetInt32() >= 4);
    }

    [Fact]
    public async Task A_manager_sees_the_buildings_they_are_assigned_to_in_the_list_envelope()
    {
        var list = await JsonAsync(await (await SignedInAsync(Mihai)).GetAsync("/api/v1/manager/buildings"));

        Assert.Equal(1, list.GetProperty("page").GetInt32());
        Assert.Equal(25, list.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, list.GetProperty("totalCount").GetInt32());
        Assert.Equal(
            ["Aurora Residence", SeedIds.SecondBuildingName],
            list.GetProperty("items").EnumerateArray().Select(b => b.GetProperty("name").GetString()!).ToArray());
    }

    [Fact]
    public async Task Paging_returns_one_page_and_the_total_for_what_the_caller_may_see()
    {
        var list = await JsonAsync(await (await SignedInAsync(Mihai)).GetAsync("/api/v1/manager/buildings?page=2&pageSize=1"));

        Assert.Equal(2, list.GetProperty("page").GetInt32());
        Assert.Equal(2, list.GetProperty("totalCount").GetInt32());
        Assert.Equal(SeedIds.SecondBuildingName, Assert.Single(list.GetProperty("items").EnumerateArray()).GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=0", "pageSize")]
    [InlineData("?pageSize=101", "pageSize")]
    public async Task Paging_rejects_values_outside_the_conventions(string query, string field)
    {
        var response = await (await SignedInAsync(Mihai)).GetAsync("/api/v1/manager/buildings" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _));
        Assert.True(problem.RootElement.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task A_manager_assigned_to_one_building_cannot_reach_the_other_buildings_units()
    {
        var email = await TestData.CreateManagerAsync(factory, SeedIds.AuroraResidence);
        var browser = await SignedInAsync(email);

        var buildings = await JsonAsync(await browser.GetAsync("/api/v1/manager/buildings"));

        Assert.Equal(1, buildings.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync($"/api/v1/units/{SeedIds.Unit4B}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await browser.GetAsync($"/api/v1/units/{SeedIds.UnitMeridian1A}")).StatusCode);
    }

    [Fact]
    public async Task A_resident_sees_only_the_unit_they_are_a_tenant_of()
    {
        var list = await JsonAsync(await (await SignedInAsync(Ana)).GetAsync("/api/v1/resident/units"));

        Assert.Equal(1, list.GetProperty("totalCount").GetInt32());
        var unit = Assert.Single(list.GetProperty("items").EnumerateArray());
        Assert.Equal(SeedIds.Unit4B, unit.GetProperty("id").GetGuid());
        Assert.Equal("4B", unit.GetProperty("number").GetString());
        Assert.Equal("Apartment", unit.GetProperty("type").GetString());
        Assert.Equal(SeedIds.AuroraResidence, unit.GetProperty("buildingId").GetGuid());
    }

    [Fact]
    public async Task The_unit_response_has_exactly_the_documented_fields()
    {
        var unit = await JsonAsync(await (await SignedInAsync(Ana)).GetAsync($"/api/v1/units/{SeedIds.Unit4B}"));

        Assert.Equal(
            ["buildingId", "id", "number", "type"],
            unit.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task A_technician_sees_assigned_buildings_and_an_empty_work_order_list()
    {
        var assignments = await JsonAsync(await (await SignedInAsync(Ioana)).GetAsync("/api/v1/technician/assignments"));

        var building = Assert.Single(assignments.GetProperty("buildings").EnumerateArray());
        Assert.Equal("Aurora Residence", building.GetProperty("name").GetString());
        Assert.Empty(assignments.GetProperty("workOrders").EnumerateArray());
    }

    [Fact]
    public async Task Me_shows_the_scope_of_each_role_for_every_persona()
    {
        var radu = await JsonAsync(await (await SignedInAsync(Radu)).GetAsync("/api/v1/me"));
        var raduRole = Assert.Single(radu.GetProperty("roles").EnumerateArray());
        Assert.Equal("Administrator", raduRole.GetProperty("role").GetString());
        Assert.Equal("Platform", raduRole.GetProperty("scope").GetProperty("type").GetString());
        Assert.Equal(JsonValueKind.Null, raduRole.GetProperty("scope").GetProperty("id").ValueKind);

        var mihai = await JsonAsync(await (await SignedInAsync(Mihai)).GetAsync("/api/v1/me"));
        var mihaiScopes = mihai.GetProperty("roles").EnumerateArray()
            .Select(r => $"{r.GetProperty("role").GetString()}:{r.GetProperty("scope").GetProperty("type").GetString()}:{r.GetProperty("scope").GetProperty("name").GetString()}")
            .Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(["BuildingManager:Building:Aurora Residence", $"BuildingManager:Building:{SeedIds.SecondBuildingName}"], mihaiScopes);

        var ioana = await JsonAsync(await (await SignedInAsync(Ioana)).GetAsync("/api/v1/me"));
        var ioanaRole = Assert.Single(ioana.GetProperty("roles").EnumerateArray());
        Assert.Equal("Technician", ioanaRole.GetProperty("role").GetString());
        Assert.Equal("Aurora Residence", ioanaRole.GetProperty("scope").GetProperty("name").GetString());
    }

    // The data model's rule (#39): periods are half-open, start inclusive and end exclusive. Start and end are days from today.
    // For a Terminated lease the end is the termination's effective date. Draft, Cancelled and Ended never grant access.
    [Theory]
    [InlineData(LeaseState.Active, -30, 30, true)]
    [InlineData(LeaseState.Active, -30, null, true)]
    [InlineData(LeaseState.Active, 0, 30, true)]
    [InlineData(LeaseState.Active, -30, 1, true)]
    [InlineData(LeaseState.Active, -30, 0, false)]
    [InlineData(LeaseState.Active, -60, -1, false)]
    [InlineData(LeaseState.Active, 1, 60, false)]
    [InlineData(LeaseState.Terminated, -30, 5, true)]
    [InlineData(LeaseState.Terminated, -30, 0, false)]
    [InlineData(LeaseState.Terminated, -30, -3, false)]
    [InlineData(LeaseState.Draft, -30, 30, false)]
    [InlineData(LeaseState.Cancelled, -30, 30, false)]
    [InlineData(LeaseState.Ended, -60, -30, false)]
    public async Task Access_follows_a_lease_in_effect_not_the_role_assignment(LeaseState state, int startDays, int? endDays, bool inEffect)
    {
        var email = await TestData.CreateResidentWithLeaseAsync(factory, state, startDays, endDays);
        var browser = await SignedInAsync(email);

        var list = await JsonAsync(await browser.GetAsync("/api/v1/resident/units"));
        var detail = await browser.GetAsync($"/api/v1/units/{SeedIds.Unit4B}");

        Assert.Equal(inEffect ? 1 : 0, list.GetProperty("totalCount").GetInt32());
        Assert.Equal(inEffect ? HttpStatusCode.OK : HttpStatusCode.NotFound, detail.StatusCode);
    }

    [Fact]
    public async Task Me_lists_the_units_a_resident_currently_has_and_nothing_once_the_lease_is_not_in_effect()
    {
        var current = await TestData.CreateResidentWithLeaseAsync(factory, LeaseState.Active, -30, 30, SeedIds.Unit4B, SeedIds.UnitAurora4A);
        var me = await JsonAsync(await (await SignedInAsync(current)).GetAsync("/api/v1/me"));
        var scopes = me.GetProperty("roles").EnumerateArray()
            .Select(r => $"{r.GetProperty("role").GetString()}:{r.GetProperty("scope").GetProperty("type").GetString()}:{r.GetProperty("scope").GetProperty("name").GetString()}")
            .ToArray();
        Assert.Equal(["Resident:Unit:4A", "Resident:Unit:4B"], scopes);

        var units = await JsonAsync(await (await SignedInAsync(current)).GetAsync("/api/v1/resident/units"));
        Assert.Equal(2, units.GetProperty("totalCount").GetInt32());

        var former = await TestData.CreateResidentWithLeaseAsync(factory, LeaseState.Ended, -60, -30);
        var formerMe = await JsonAsync(await (await SignedInAsync(former)).GetAsync("/api/v1/me"));
        Assert.Empty(formerMe.GetProperty("roles").EnumerateArray());
    }

    [Fact]
    public async Task A_stale_unit_scope_on_a_resident_assignment_grants_nothing_and_is_not_shown()
    {
        var email = await TestData.CreateResidentWithOnlyAStaleUnitScopeAsync(factory);
        var browser = await SignedInAsync(email);

        var me = await JsonAsync(await browser.GetAsync("/api/v1/me"));
        var units = await JsonAsync(await browser.GetAsync("/api/v1/resident/units"));
        var detail = await browser.GetAsync($"/api/v1/units/{SeedIds.Unit4B}");

        Assert.Empty(me.GetProperty("roles").EnumerateArray());
        Assert.Equal(0, units.GetProperty("totalCount").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
    }
}

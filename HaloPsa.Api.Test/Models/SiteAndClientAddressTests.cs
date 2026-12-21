using AwesomeAssertions;
using HaloPsa.Api.Models.Clients;
using HaloPsa.Api.Models.Sites;
using System.Text.Json;

namespace HaloPsa.Api.Test.Models;

/// <summary>
/// Reads the address, main site and account manager fields of a site and a client under the names Halo's API
/// specification gives them. The shapes come from the specification, not a live response: the sandbox refuses site
/// and client reads.
/// </summary>
public class SiteAndClientAddressTests
{
	[Fact]
	public void Site_ReadsItsDeliveryAndInvoiceAddresses()
	{
		const string json = """
			{"id":31,"name":"Head Office","client_id":21.0,"maincontact_id":5,"maincontact_name":"Jo",
			"delivery_address":{"id":9,"line1":"1 High Street","line2":"Floor 2","line3":"Reading","line4":"Berkshire","postcode":"RG1 1AA","site_id":31},
			"delivery_address_line1":"1 High Street","delivery_address_line5":"RG1 1AA",
			"invoice_address":{"line1":"PO Box 4","postcode":"RG1 9ZZ"},"invoice_address_isdelivery":false,"timezone":"GMT Standard Time"}
			""";

		var site = JsonSerializer.Deserialize<Site>(json)!;

		_ = site.DeliveryAddress.Should().BeEquivalentTo(new
		{
			Id = 9,
			Line1 = "1 High Street",
			Line2 = "Floor 2",
			Line3 = "Reading",
			Line4 = "Berkshire",
			Postcode = "RG1 1AA",
			SiteId = 31
		}, options => options.ExcludingMissingMembers());
		_ = site.DeliveryAddressLine1.Should().Be("1 High Street");
		_ = site.DeliveryAddressLine5.Should().Be("RG1 1AA");
		_ = site.InvoiceAddress!.Postcode.Should().Be("RG1 9ZZ");
		_ = site.InvoiceAddressIsDelivery.Should().BeFalse();
		_ = site.MainContactId.Should().Be(5);
		_ = site.MainContactName.Should().Be("Jo");
		_ = site.ClientId.Should().Be(21);
		_ = site.AdditionalProperties!["timezone"].GetString().Should().Be("GMT Standard Time");
	}

	[Fact]
	public void Site_WithoutAddresses_LeavesThemNull()
	{
		var site = JsonSerializer.Deserialize<Site>("""{"id":1,"name":"S"}""")!;

		_ = site.DeliveryAddress.Should().BeNull();
		_ = site.InvoiceAddress.Should().BeNull();
		_ = site.AdditionalProperties.Should().BeNull();
	}

	[Fact]
	public void Client_ReadsItsMainSiteAddressesAndAccountManager()
	{
		const string json = """
			{"id":21,"name":"Contoso","main_site_id":31,"main_site_name":"Head Office",
			"main_delivery_address":{"line1":"1 High Street","postcode":"RG1 1AA"},
			"main_invoice_address":{"line1":"PO Box 4","postcode":"RG1 9ZZ"},
			"accountmanagertech":12,"accountmanagertech_name":"Jo Bloggs","accountmanagertech_email":"jo@example.invalid",
			"accountownertech":3}
			""";

		var client = JsonSerializer.Deserialize<Client>(json)!;

		_ = client.MainSiteId.Should().Be(31);
		_ = client.MainSiteName.Should().Be("Head Office");
		_ = client.MainDeliveryAddress!.Postcode.Should().Be("RG1 1AA");
		_ = client.MainInvoiceAddress!.Line1.Should().Be("PO Box 4");
		_ = client.AccountManagerAgentId.Should().Be(12);
		_ = client.AccountManagerName.Should().Be("Jo Bloggs");
		_ = client.AccountManagerEmailAddress.Should().Be("jo@example.invalid");
		_ = client.AdditionalProperties!["accountownertech"].GetInt32().Should().Be(3);
	}

	[Fact]
	public void SiteAndClient_ReadIdsHaloSendsAsDecimalsOrStrings()
	{
		var site = JsonSerializer.Deserialize<Site>("""{"id":31,"maincontact_id":5.0,"delivery_address":{"id":"9","site_id":31.0}}""")!;
		var client = JsonSerializer.Deserialize<Client>("""{"id":21,"main_site_id":31.0,"accountmanagertech":"12"}""")!;

		_ = site.MainContactId.Should().Be(5);
		_ = site.DeliveryAddress!.Id.Should().Be(9);
		_ = site.DeliveryAddress.SiteId.Should().Be(31);
		_ = client.MainSiteId.Should().Be(31);
		_ = client.AccountManagerAgentId.Should().Be(12);
	}

	[Fact]
	public void SiteAndClient_LeaveNullIdsNull_AndWriteThemBack()
	{
		var client = JsonSerializer.Deserialize<Client>("""{"id":21,"main_site_id":null}""")!;

		_ = client.MainSiteId.Should().BeNull();
		_ = client.AccountManagerAgentId.Should().BeNull();
		_ = JsonSerializer.Serialize(client with { AccountManagerAgentId = 12 }).Should().Contain("\"main_site_id\":null").And.Contain("\"accountmanagertech\":12");
	}

	[Fact]
	public void Client_FromAListRead_HasIdsButNoAddresses()
	{
		var client = JsonSerializer.Deserialize<Client>("""{"id":21,"name":"Contoso","main_site_id":31,"accountmanagertech":-1}""")!;

		_ = client.MainSiteId.Should().Be(31);
		_ = client.AccountManagerAgentId.Should().Be(-1);
		_ = client.MainDeliveryAddress.Should().BeNull();
		_ = client.AccountManagerName.Should().BeNull();
	}
}

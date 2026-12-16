namespace Stackage.OAuth2.Fake.Tests.Endpoints;

using System.Text.Json.Serialization;
using System.Threading.Tasks;
using NUnit.Framework;

public class WellKnownEndpointsTests
{
   [TestCase("logout")]
   [TestCase("alternate/logout")]
   public async Task openid_configuration_contains_end_session_endpoint_with_logout_path(string path)
   {
      var factory = new OAuth2FakeWebApplicationFactory();

      factory.Settings = factory.Settings with { IssuerUrl = "http://arbitrary-issuer", LogoutPath = $"/{path}" };

      var httpClient = factory.CreateClient();

      var httpResponse = await httpClient.GetAsync("/.well-known/openid-configuration");

      var openIdConfigurationResponse = await httpResponse.ParseAsync<OpenIdConfigurationResponse>();

      Assert.That(openIdConfigurationResponse.EndSessionEndpoint, Is.EqualTo($"http://arbitrary-issuer/{path}"));
   }

   [Test]
   public async Task openid_configuration_contains_response_modes_supported()
   {
      var factory = new OAuth2FakeWebApplicationFactory();

      var httpClient = factory.CreateClient();

      var httpResponse = await httpClient.GetAsync("/.well-known/openid-configuration");

      var openIdConfigurationResponse = await httpResponse.ParseAsync<OpenIdConfigurationResponse>();

      Assert.That(openIdConfigurationResponse.ResponseModesSupported, Is.EqualTo(new[] { "query", "fragment" }));
   }

   private record OpenIdConfigurationResponse(
      [property: JsonPropertyName("end_session_endpoint")] string EndSessionEndpoint,
      [property: JsonPropertyName("response_modes_supported")] string[] ResponseModesSupported);
}

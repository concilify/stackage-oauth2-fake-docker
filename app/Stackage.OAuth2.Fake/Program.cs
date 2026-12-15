using System.IO.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stackage.OAuth2.Fake;
using Stackage.OAuth2.Fake.Endpoints;
using Stackage.OAuth2.Fake.GrantTypeHandlers;
using Stackage.OAuth2.Fake.Middleware;
using Stackage.OAuth2.Fake.Model.Authorization;
using Stackage.OAuth2.Fake.Services;
using Stackage.OAuth2.Fake.Services.ProviderClaimsPolicies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IFileSystem, FileSystem>();
builder.Services.AddSingleton<IUserStore, UserStore>();

builder.Services.AddSingleton(builder.Configuration.Get<Settings>()!);
builder.Services.AddSingleton<AuthorizationCache<UserAuthorization>>();
builder.Services.AddSingleton<AuthorizationCache<DeviceAuthorization>>();
builder.Services.AddSingleton<AuthorizationCache<RefreshAuthorization>>();
builder.Services.AddSingleton<JsonWebKeyCache>();
builder.Services.AddSingleton<CapturedRequestCache>();

builder.Services.AddTransient<IGrantTypeHandler, AuthorizationCodeGrantTypeHandler>();
builder.Services.AddTransient<IGrantTypeHandler, DeviceCodeGrantTypeHandler>();
builder.Services.AddTransient<IGrantTypeHandler, RefreshTokenGrantTypeHandler>();
builder.Services.AddTransient<ITokenGenerator, TokenGenerator>();
builder.Services.AddTransient<IClaimsSerializer, ClaimsSerializer>();

builder.Services.AddTransient<IProviderClaimsPolicy, DefaultProviderClaimsPolicy>();
builder.Services.AddTransient<IProviderClaimsPolicy, EntraProviderClaimsPolicy>();
builder.Services.AddTransient<IProviderClaimsPolicy, GoogleProviderClaimsPolicy>();

builder.Services.AddTransient<RequestCaptureMiddleware>();

builder.Services.AddAllowedOriginsCorsPolicy();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseCors();
app.UseMiddleware<RequestCaptureMiddleware>();

app.MapWellKnownEndpoints();
app.MapAuthorizationEndpoints();
app.MapTokenEndpoint();
app.MapLogoutEndpoint();
app.MapInternalEndpoints();

app.Run();

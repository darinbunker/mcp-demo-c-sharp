using McpDemo.Integrations.Interfaces;
using McpDemo.Server.Tools;
using McpDemo.Server;
using Moq;
using Xunit;

namespace McpDemo.Server.Tests;

public class ToolTests
{
    [Fact]
    public void WhoAmI_ReturnsCorrectJson()
    {
        // Arrange
        var mockState = new DemoRuntimeState();
        var mockJira = new Mock<IJiraService>();
        var tools = new DemoTools(mockState, mockJira.Object);
        var user = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity([
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "testuser")
        ], "TestAuth"));

        // Act
        var result = tools.WhoAmI(user);

        // Assert
        Assert.Contains("testuser", result);
        Assert.Contains("authenticated\": true", result);
    }

    [Fact]
    public void SubscriptionSnapshot_StartsEmpty()
    {
        // Arrange
        var mockState = new DemoRuntimeState();
        var mockJira = new Mock<IJiraService>();
        var tools = new DemoTools(mockState, mockJira.Object);

        // Act
        var result = tools.SubscriptionSnapshot();

        // Assert
        Assert.Contains("count\": 0", result);
    }
}

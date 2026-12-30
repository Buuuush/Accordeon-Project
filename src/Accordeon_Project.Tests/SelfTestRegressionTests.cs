namespace Accordeon_Project.Tests;

public class SelfTestRegressionTests
{
    [Fact]
    public void SelfTest_Run_ToutesLesAssertionsPassent()
    {
        var (passed, total, failures) = SelfTest.Run();

        Assert.True(total > 0);
        Assert.Equal(total, passed);
        Assert.Empty(failures);
    }
}
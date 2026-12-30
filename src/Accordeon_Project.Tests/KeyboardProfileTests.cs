namespace Accordeon_Project.Tests;

public class KeyboardProfileTests
{
    [Fact]
    public void Current_ChargeDepuisLaRessourceEmbarquee()
    {
        var profile = KeyboardProfile.Current;
        Assert.Equal("Sol/Do", profile.Name);
        Assert.Equal("Sol4", profile.ReferenceNote);
    }

    [Fact]
    public void Current_ComporteTroisRangées()
    {
        var profile = KeyboardProfile.Current;
        Assert.Equal(3, profile.Rows.Length);
        Assert.Equal(new[] { "extérieure", "médiane", "intérieure" }, profile.RowNames);
    }

    [Fact]
    public void Current_BoutonsParRangée()
    {
        var profile = KeyboardProfile.Current;
        Assert.Equal(new[] { 11, 10, 9 }, profile.Rows.Select(r => r.Push.Length).ToArray());
        Assert.Equal(new[] { 11, 10, 9 }, profile.Rows.Select(r => r.Pull.Length).ToArray());
        Assert.Equal(new[] { "", "'", "''" }, profile.Rows.Select(r => r.Suffix).ToArray());
    }

    [Fact]
    public void Current_GeometrieReproduitLaDisposition()
    {
        var profile = KeyboardProfile.Current;
        Assert.Equal(300, profile.Width);
        Assert.Equal(845, profile.Height);
        Assert.Equal(68, profile.Diameter);
        Assert.Equal(new double[] { 78, 150, 222 }, profile.RowX);
        Assert.Equal(new[] { 11, 10, 9 }, profile.RowY.Select(y => y.Length).ToArray());
    }

    [Fact]
    public void Current_ParcoursIdentiqueACeluiDuCoach()
    {
        var course = KeyboardProfile.Current.Course;
        Assert.Equal(9, course.Length);
        Assert.Equal(Coach.Course.Count, course.Length);
        Assert.All(course, (step, i) =>
        {
            Assert.Equal(step.Title, Coach.Course[i].Title);
            Assert.Equal(step.Row, Coach.Course[i].Row);
            Assert.Equal(Enum.Parse<Skill>(step.Skill), Coach.Course[i].Skill);
        });
    }

    [Fact]
    public void Current_CouvreLes60PositionsEt38NotesAttendues()
    {
        Assert.Equal(60, Keyboard.RightHand.Count);
        Assert.Equal(38, Keyboard.RightHand.Select(k => k.Midi).Distinct().Count());
    }
}
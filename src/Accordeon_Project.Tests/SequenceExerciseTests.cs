namespace Accordeon_Project.Tests;

public class SequenceExerciseTests
{
    private static readonly Position[] Positions =
    [
        new Position("La'", "Poussé", 69),
        new Position("Si'", "Poussé", 71),
        new Position("Do'", "Tiré", 72),
    ];

    [Fact]
    public void ConstructeurSansPosition_LeveArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new SequenceExercise([]));
    }

    [Fact]
    public void SubmitCorrect_FaitAvancerLaSequence()
    {
        var exercise = new SequenceExercise(Positions);
        Assert.Equal(0, exercise.CurrentIndex);
        Assert.Equal(69, exercise.Current!.Midi);

        Assert.True(exercise.Submit(69, "Poussé"));
        Assert.Equal(1, exercise.CurrentIndex);
        Assert.Equal(71, exercise.Current!.Midi);
    }

    [Fact]
    public void SubmitFaux_IncrementeLesErreursEtResteSurLaMemeEtape()
    {
        var exercise = new SequenceExercise(Positions);

        Assert.False(exercise.Submit(71, "Poussé")); // mauvaise note
        Assert.Equal(0, exercise.CurrentIndex);
        Assert.Equal(1, exercise.CurrentStepErrors);
        Assert.Equal(1, exercise.TotalErrors);

        Assert.False(exercise.Submit(69, "Tiré")); // mauvais soufflet
        Assert.Equal(0, exercise.CurrentIndex);
        Assert.Equal(2, exercise.CurrentStepErrors);
        Assert.Equal(2, exercise.TotalErrors);
    }

    [Fact]
    public void SouffletNull_ValideSurLeSeulMidi()
    {
        var exercise = new SequenceExercise(Positions);
        Assert.True(exercise.Submit(69)); // MIDI seul, sans soufflet
        Assert.Equal(1, exercise.CurrentIndex);
    }

    [Fact]
    public void SequenceTerminee_PropresEtProgressUnitaire()
    {
        var exercise = new SequenceExercise(Positions);
        Assert.False(exercise.IsCompleted);
        Assert.Equal(0, exercise.CompletedSteps);

        exercise.Submit(69, "Poussé");
        exercise.Submit(71, "Poussé");
        Assert.False(exercise.IsCompleted);
        Assert.Equal(2, exercise.CompletedSteps);

        exercise.Submit(72, "Tiré");
        Assert.True(exercise.IsCompleted);
        Assert.Equal(3, exercise.CompletedSteps);
        Assert.Equal(1, exercise.Progress);
    }

    [Fact]
    public void Reset_ReinitialiseLaSequence()
    {
        var exercise = new SequenceExercise(Positions);
        exercise.Submit(69, "Poussé");
        exercise.Submit(71, "Poussé");

        exercise.Reset();

        Assert.Equal(0, exercise.CurrentIndex);
        Assert.Equal(0, exercise.TotalErrors);
        Assert.Equal(0, exercise.CompletedSteps);
        Assert.False(exercise.IsCompleted);
    }

    [Fact]
    public void Summary_DecritLaSequenceTerminee()
    {
        var exercise = new SequenceExercise(Positions);
        exercise.Submit(69, "Poussé");
        exercise.Submit(71, "Poussé");
        exercise.Submit(72, "Tiré");

        var summary = exercise.Summary();
        Assert.Contains("3", summary);
        Assert.Contains("0", summary);
    }
}
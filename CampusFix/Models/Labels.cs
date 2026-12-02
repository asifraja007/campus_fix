namespace CampusFix.Models;
public static class Labels
{
    public static string StageName(Stage s) => s == Stage.InProgress ? "In progress" : s.ToString();
}

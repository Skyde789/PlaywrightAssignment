using Microsoft.Playwright;


class GameStats
{
    public string? RefereeURL { get; set; }
    public int? YellowCards { get; set; }
    public int? RedCards { get; set; }
    public bool IsCorrectReferee => RefereeURL == targetRefereeURL;

    string targetRefereeURL = "";

    public GameStats(string url, int targetID)
    {
        RefereeURL = url;
        targetRefereeURL = $"/person/{targetID}/referee";
    }

    public override string ToString()
    {
        return "IsTargetReferee: " + IsCorrectReferee + "\nYellow Cards: " + YellowCards + "\nRed Cards: " + RedCards;
    }
}

class Program
{
    static async Task Main(string[] args)
    {

        int targetID = 0;
        while (true)
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("Hello, please input the Palloliitto ID of your referee to scrape their latest season\n(tulospalvelu.palloliitto.fi/person/XXXXXX/referee)\nExample input: 12345\n");
                string input = Console.ReadLine();

                if (int.TryParse(input, out int res))
                {
                    targetID = res;
                    break;
                }
                else
                {
                    Console.WriteLine("\nPlease enter only numbers!\n\nPress enter to continue...");
                    Console.ReadLine();
                }
            }

            using var playwright = await Playwright.CreateAsync();

            await using var browser = await playwright.Chromium.LaunchAsync(new()
            {
                Headless = true,
            });

            var page = await browser.NewPageAsync();

            Console.WriteLine($"https://tulospalvelu.palloliitto.fi/person/{targetID}/referee");
            List<string> matchIDs = await ScrapeMatchIDs($"https://tulospalvelu.palloliitto.fi/person/{targetID}/referee", page);

            int completed = 0;

            var semaphore = new SemaphoreSlim(5);
            var scrapeTasks = matchIDs.Select(async match =>
            {
                await semaphore.WaitAsync();
                try
                {
                    var matchPage = await browser.NewPageAsync();
                    try
                    {
                        var result = await ScrapeGame($"https://tulospalvelu.palloliitto.fi/match/{match}/", matchPage, targetID);
                        return result;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"\nError scraping match {match}: {ex.Message}");
                        return new GameStats(null, targetID);
                    }
                    finally
                    {
                        await matchPage.CloseAsync();
                    }
                }
                finally
                {
                    Interlocked.Increment(ref completed);
                    double percent = (double)completed / matchIDs.Count * 100;
                    Console.Write($"\rProgress: {completed}/{matchIDs.Count} ({percent:F1}%)");
                    semaphore.Release();
                }
            });

            var allResults = await Task.WhenAll(scrapeTasks);

            var stats = allResults.Where(s => s.IsCorrectReferee).ToList();

            double yellowcards = 0;
            double redcards = 0;

            foreach (var match in stats)
            {
                yellowcards += (double)match.YellowCards;
                redcards += (double)match.RedCards;
            }

            await page.GotoAsync($"https://tulospalvelu.palloliitto.fi/person/{targetID}/referee");
            var targetElements = page.Locator("h2");
            var refereeName = await targetElements.Nth(0).InnerTextAsync();
            Console.Clear();

            if (stats.Count == 0)
            {
                Console.WriteLine("\nNo matches found for this referee. Check the referee ID or if they have any games listed this season.");
            }
            else
            {
                Console.WriteLine(
                    $"End results:\n\n[Referee]\nName: {refereeName}\nID: {targetID}\n\n[Games scraped]\n{matchIDs.Count} matches, {stats.Count} as the main referee ({Math.Round((double)stats.Count / matchIDs.Count * 100)}%)" +
                    $"\n\n[Yellow cards]\nTotal: {yellowcards} \nAverage: {Math.Round((decimal)(yellowcards / stats.Count), 1)}" +
                    $"\n\n[Red cards]\nTotal: {redcards} \nAverage: {Math.Round((decimal)(redcards / stats.Count), 1)}");
            }
            Console.WriteLine("\n\nPress enter to exit...");
            Console.ReadLine();
        }
    }

    static async Task<List<string>> ScrapeMatchIDs(string link, IPage page)
    {
        await page.GotoAsync(link);
        List<string> ids = new List<string>();

        await page.WaitForSelectorAsync(".v-icon.notranslate.detailbutton.v-icon", new()
        {
            Timeout = 30000
        });

        var targetElements = page.Locator(".v-icon.notranslate.detailbutton.v-icon");
        for (var index = 0; index < await targetElements.CountAsync(); index++)
        {
            var targetStat = targetElements.Nth(index);
            var id = await targetStat.GetAttributeAsync("matchid");

            Console.WriteLine(id + " - index: " + index);
            ids.Add(id);
        }
        return ids;
    }

    static async Task<GameStats> ScrapeGame(string link, IPage page, int targetID)
    {
        await page.GotoAsync(link + "lineups");

        await page.WaitForSelectorAsync("tr:has(td.refrole)", new()
        {
            Timeout = 10000
        });

        var targetElements = page.Locator("tr:has(td.refrole)");
        var mainReferee = targetElements.Nth(0);

        var linkLocator = mainReferee.Locator("td >> a");
        var refereeLink = await linkLocator.GetAttributeAsync("href");

        GameStats stats = new GameStats(refereeLink, targetID);

        if (!stats.IsCorrectReferee)
            return stats;

        await page.GotoAsync(link + "stats");

        targetElements = page.Locator(".slimstatwrapper:has(div.text)");
        for (var index = 0; index < await targetElements.CountAsync(); index++)
        {
            if (index == 0 || index > 2) continue;

            var targetStat = targetElements.Nth(index);

            var team1Stat = await targetStat.Locator(".tA").InnerTextAsync();
            var team2Stat = await targetStat.Locator(".tB").InnerTextAsync();

            if (index == 1)
                stats.RedCards = int.Parse(team1Stat) + int.Parse(team2Stat);
            if (index == 2)
                stats.YellowCards = int.Parse(team1Stat) + int.Parse(team2Stat);
        }

        return stats;
    }
}
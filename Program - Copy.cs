/*using Microsoft.Playwright;
using CsvHelper;
using System.Globalization;


class ChampionStats
{
    public string? Name { get; set; }
    public string? Tier { get; set; }
    public string? WinRate { get; set; }
    public string? Rank { get; set; }
    public string? PickRate { get; set; }
    public string? BanRate { get; set; }
    public string? SampleSize { get; set; }

    public ChampionStats(List<string> results)
    {
        Tier = results[0];
        WinRate = results[1];   
        Rank = results[2];
        PickRate = results[3];
        BanRate = results[4];
        SampleSize = results[5];
        Name = results[6];
    }

    public override string ToString()
    {
        return $"Champion: {Name}\nTier: {Tier}\nWin Rate: {WinRate}\nRank: {Rank}\nPick Rate: {PickRate}\nBan Rate: {BanRate}\nSample Size: {SampleSize}";
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        List<ChampionStats> ChampionStatList = new List<ChampionStats>();
        List<string> results = new List<string>();
        List<string> championURLs = new List<string>();

        using var playwright = await Playwright.CreateAsync();

        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            Headless = true, // set to "false" while developing
        });
        
        var page = await browser.NewPageAsync();
   
        var html = await page.ContentAsync();
        await page.GotoAsync("https://u.gg/lol/champions");
        // All champions list page scraping
        var productHTMLElements = page.Locator("css=.group.w-full.mx-auto");
        {
            for (var index = 0; index < await productHTMLElements.CountAsync(); index++)
            {
                // get the current product HTML element
                var productHTMLElement = productHTMLElements.Nth(index);

                var url = await productHTMLElement.GetAttributeAsync("href");

                championURLs.Add(url);
            }
        }

        foreach (var url in championURLs) 
        {
            await page.GotoAsync("https://u.gg" + url);

            // Champion page scraping
            productHTMLElements = page.Locator("css=.flex.flex-col.items-center.justify-center.py-\\[24px\\].max-xs\\:py-\\[12px\\].whitespace-nowrap");

            Console.WriteLine(url);

            for (var index = 0; index < await productHTMLElements.CountAsync(); index++)
            {
                var productHTMLElement = productHTMLElements.Nth(index);

                var result = (await productHTMLElement
                    .Locator("div.font-extrabold")
                    .TextContentAsync())?.Trim();

                results.Add(result);
            }

            var championName = (await page.Locator("h1 span.mr-\\[12px\\].text-\\[36px\\].font-semibold")
                .TextContentAsync())?.Trim();

            results.Add(championName);

            ChampionStatList.Add(new ChampionStats(results));
            results.Clear();
        }

        // create the CSV output file
        using (var writer = new StreamWriter("products.csv"))
        using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
        {
            csv.WriteRecords(ChampionStatList);
        }
    }
}*/
using System.Diagnostics;
using MealPlanner.Data;

SQLitePCL.Batteries_V2.Init();

string outPath = args.Length > 0
    ? args[0]
    : Path.Combine(AppContext.BaseDirectory, "recipes.db");

if (File.Exists(outPath)) File.Delete(outPath);

var sw = Stopwatch.StartNew();
Console.WriteLine("Генерирую рецепты...");

var store = new RecipeStore(outPath);
store.Seed();
int count = store.Count();
store.Close();         // ← добавить

Console.WriteLine($"Записано: {count} рецептов");
Console.WriteLine($"Файл: {outPath}");
Console.WriteLine($"Размер: {new FileInfo(outPath).Length / 1024} КБ");
Console.WriteLine($"Время: {sw.Elapsed.TotalSeconds:F1} сек");
Console.WriteLine();
Console.WriteLine(@"Скопируй файл в MealPlanner.App\Resources\Raw\recipes.db");
Console.WriteLine("Нажми любую клавишу...");
Console.ReadKey();
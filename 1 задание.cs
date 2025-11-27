using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public class Request { public string Path; public Dictionary<string, string> Headers = new(); }
public class Response { public int StatusCode = 200; public string Body; public bool IsEnded; }

public class RequestPipeline
{
    private readonly List<Func<Request, Response, Func<Task>, Task>> _components = new();

    public RequestPipeline Use(Func<Request, Response, Func<Task>, Task> middleware)
    {
        _components.Add(middleware);
        return this;
    }

    public Task Execute(Request request, Response response)
    {
        Func<Task> next = () => Task.CompletedTask;

        foreach (var component in _components.AsEnumerable().Reverse())
        {
            var current = component;
            var previous = next;
            next = () => current(request, response, previous);
        }

        return next();
    }
}

// Пример 5 middleware
public static class Middlewares
{
    public static Func<Request, Response, Func<Task>, Task> Logging() => async (req, res, next) =>
    {
        Console.WriteLine($"[LOG] {DateTime.Now:HH:mm:ss} → {req.Path}");
        await next();
    };

    public static Func<Request, Response, Func<Task>, Task> Authentication() => async (req, res, next) =>
    {
        if (!req.Headers.ContainsKey("Authorization"))
        {
            res.StatusCode = 401;
            res.Body = "Unauthorized";
            res.IsEnded = true;
            return;
        }
        await next();
    };

    public static Func<Request, Response, Func<Task>, Task> Caching() => async (req, res, next) =>
    {
        if (req.Path == "/api/data")
        {
            res.Body = "[Данные из кэша]";
            res.IsEnded = true;
            return;
        }
        await next();
    };

    public static Func<Request, Response, Func<Task>, Task> ErrorHandling() => async (req, res, next) =>
    {
        try { await next(); }
        catch (Exception ex)
        {
            res.StatusCode = 500;
            res.Body = $"Ошибка: {ex.Message}";
        }
    };

    public static Func<Request, Response, Func<Task>, Task> Compression() => async (req, res, next) =>
    {
        await next();
        if (!res.IsEnded && (res.Body?.Length ?? 0) > 200)
            Console.WriteLine("[Compression] Ответ сжат");
    };
}

// Тест
public class Program
{
    public static async Task Main()
    {
        var pipeline = new RequestPipeline()
            .Use(Middlewares.Logging())
            .Use(Middlewares.Authentication())
            .Use(Middlewares.Caching())
            .Use(Middlewares.ErrorHandling())
            .Use(Middlewares.Compression());

        var req = new Request { Path = "/api/data", Headers = { ["Authorization"] = "Bearer 123" } };
        var res = new Response();

        await pipeline.Execute(req, res);

        Console.WriteLine($"Status: {res.StatusCode}, Body: {res.Body}");
    }
}
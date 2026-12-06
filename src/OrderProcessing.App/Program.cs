using OrderProcessing.App;

// Work out the file paths from the command line, run the app, and return its exit code.
return new AppRunner(Console.Out).Run(args, Directory.GetCurrentDirectory());

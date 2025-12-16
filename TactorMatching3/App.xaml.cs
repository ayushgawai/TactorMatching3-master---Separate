using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace TactorMatching3
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// Supports both GUI mode (default) and command-line mode for automation
    /// </summary>
    public partial class App : Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // Check for command-line arguments
            if (e.Args.Length > 0)
            {
                // Run in headless mode (no UI)
                int exitCode = await RunHeadlessMode(e.Args);
                
                // Force exit the entire process to release all resources
                Environment.Exit(exitCode);
            }
            else
            {
                // No arguments - show UI
                MainWindow = new MainWindow();
                MainWindow.Show();
            }
        }
        
        /// <summary>
        /// Run the application in headless mode based on command-line arguments.
        /// Expected arguments:
        ///   --direction <seatback-left|seatback-right|wrist-left|wrist-right> (REQUIRED)
        ///   [--level <far|mid|near>]  (optional, default: far)
        ///   [--mode <sequential|simultaneous>]  (optional, default: sequential)
        ///   [--frequency <Hz>]  (optional, default: 250)
        ///   [--urgency-timing]  (optional flag: use urgency timing instead of default 107.5ms)
        ///   [--duration <milliseconds>]  (optional, for continuous play)
        /// </summary>
        private async Task<int> RunHeadlessMode(string[] args)
        {
            try
            {
                // Parse command-line arguments
                var parsedArgs = ParseArguments(args);
                
                if (!parsedArgs.ContainsKey("direction"))
                {
                    ShowUsage();
                    return 1;
                }
                
                string direction = parsedArgs["direction"];
                string level = parsedArgs.ContainsKey("level") ? parsedArgs["level"] : "far"; // Default: far
                string mode = parsedArgs.ContainsKey("mode") ? parsedArgs["mode"] : "simultaneous"; // Default: simultaneous
                int frequencyHz = parsedArgs.ContainsKey("frequency") ? int.Parse(parsedArgs["frequency"]) : 250; // Default: 250Hz
                bool customTiming = parsedArgs.ContainsKey("urgency-timing") ? false : true; // Default: custom-timing (107.5ms), unless urgency-timing specified
                int duration = parsedArgs.ContainsKey("duration") ? int.Parse(parsedArgs["duration"]) : 0;
                
                // Run headless
                var runner = new HeadlessRunner();
                int exitCode = await runner.RunAsync(direction, level, duration, mode, frequencyHz, customTiming);
                return exitCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: Failed to execute command-line mode: {ex.Message}");
                return 1;
            }
        }
        
        /// <summary>
        /// Parse command-line arguments into a dictionary.
        /// Supports: --key value format
        /// </summary>
        private Dictionary<string, string> ParseArguments(string[] args)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--") && i + 1 < args.Length)
                {
                    string key = args[i].Substring(2); // Remove "--"
                    string value = args[i + 1];
                    result[key] = value;
                    i++; // Skip next argument (it's the value)
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// Show command-line usage help.
        /// </summary>
        private void ShowUsage()
        {
            Console.WriteLine("TactorMatching3 - Command-Line Usage");
            Console.WriteLine("====================================");
            Console.WriteLine();
            Console.WriteLine("Run with UI (interactive mode):");
            Console.WriteLine("  TactorMatching3.exe");
            Console.WriteLine();
            Console.WriteLine("Run in headless mode (automated):");
            Console.WriteLine("  TactorMatching3.exe --direction <dir> [--level <lvl>] [--mode <mode>] [--frequency <Hz>] [--urgency-timing] [--duration <ms>]");
            Console.WriteLine();
            Console.WriteLine("Required Arguments:");
            Console.WriteLine("  --direction   Direction of tactile feedback");
            Console.WriteLine("                Values: seatback-left, seatback-right, wrist-left, wrist-right");
            Console.WriteLine();
            Console.WriteLine("Optional Arguments:");
            Console.WriteLine("  --level       Urgency level (default: far)");
            Console.WriteLine("                Values: far, mid, near");
            Console.WriteLine();
            Console.WriteLine("  --mode        Pattern mode (default: simultaneous)");
            Console.WriteLine("                Values: simultaneous, sequential");
            Console.WriteLine();
            Console.WriteLine("  --frequency   Frequency in Hz (default: 250)");
            Console.WriteLine("                Example: 250 for 250Hz");
            Console.WriteLine();
            Console.WriteLine("  --urgency-timing Use urgency-based timing instead of 107.5ms");
            Console.WriteLine("                Default: 107.5ms ON/OFF pattern");
            Console.WriteLine("                If specified: Uses urgency timing (far/mid/near)");
            Console.WriteLine();
            Console.WriteLine("  --duration    Duration to play pattern in milliseconds");
            Console.WriteLine("                If not specified, plays pattern once and exits");
            Console.WriteLine();
            Console.WriteLine("Examples:");
            Console.WriteLine("  TactorMatching3.exe --direction seatback-left");
            Console.WriteLine("  TactorMatching3.exe --direction wrist-right --mode simultaneous");
            Console.WriteLine("  TactorMatching3.exe --direction seatback-left --level near --mode simultaneous");
            Console.WriteLine("  TactorMatching3.exe --direction wrist-right --urgency-timing --level mid");
            Console.WriteLine("  TactorMatching3.exe --direction seatback-left --duration 5000");
            Console.WriteLine();
        }
    }
}

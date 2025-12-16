using System;

namespace TactorMatching3.Haptics
{
    /// <summary>
    /// Factory to create backend instances based on config.
    /// </summary>
    public static class BackendFactory
    {
        public static IHapticsBackend Create(string backendType)
        {
            switch (backendType?.ToLowerInvariant())
            {
                case "mock":
                    return new MockHapticsBackend();
                case "taction":
                case "tdk":
                    return new TactionHapticsBackend();
                default:
                    throw new ArgumentException($"Unknown backend type: {backendType}. Use 'mock' or 'taction'.");
            }
        }
    }
}

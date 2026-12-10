using System;
using IPA.Loader;
using System.Linq;

namespace Camera2.Utils
{
    internal static class ModMapUtil
    {
        private static readonly bool IsModCapable = PluginManager.EnabledPlugins.Any(x => x.Name is "MappingExtensions" or "NoodleExtensions");
        private static readonly bool HasSongCore = PluginManager.EnabledPlugins.Any(x => x.Name == "SongCore"); // failsafe, Noodle / MapEx do require it themselves technically

#if PRE_1_37_1
        public static bool IsProbablyWallMap(IDifficultyBeatmap map) => IsModCapable && IsModdedMap(map);
        public static bool IsModdedMap(IDifficultyBeatmap map) => HasSongCore && IsModCapable && HasRequirement(map, IsModMapRequirement);
        public static bool IsVivifyMap(IDifficultyBeatmap map) => HasSongCore && HasRequirement(map, IsVivifyRequirement);
#elif PRE_1_40_8
        public static bool IsProbablyWallMap(BeatmapLevel map, BeatmapKey beatmapKey) => IsModCapable && IsModdedMap(map, beatmapKey);
        public static bool IsModdedMap(BeatmapLevel map, BeatmapKey beatmapKey) => HasSongCore && IsModCapable && HasRequirement(map, beatmapKey, IsModMapRequirement);
        public static bool IsVivifyMap(BeatmapLevel map, BeatmapKey beatmapKey) => HasSongCore && HasRequirement(map, beatmapKey, IsVivifyRequirement);
#else
        public static bool IsProbablyWallMap(BeatmapKey beatmapKey) => IsModCapable && IsModdedMap(beatmapKey);
        public static bool IsModdedMap(BeatmapKey beatmapKey) => HasSongCore && IsModCapable && HasRequirement(beatmapKey, IsModMapRequirement);
        public static bool IsVivifyMap(BeatmapKey beatmapKey) => HasSongCore && HasRequirement(beatmapKey, IsVivifyRequirement);
#endif

        private static bool IsModMapRequirement(string req) => req is "Mapping Extensions" or "Noodle Extensions";
        private static bool IsVivifyRequirement(string req) => req == "Vivify";

        // Separate method so we don't throw if there is no SongCore
#if PRE_1_37_1
        private static bool HasRequirement(IDifficultyBeatmap map, Func<string, bool> requirement)
#elif PRE_1_40_8
        private static bool HasRequirement(BeatmapLevel map, BeatmapKey beatmapKey, Func<string, bool> requirement)
#else
        private static bool HasRequirement(BeatmapKey beatmapKey, Func<string, bool> requirement)
#endif
        {
            try
            {
#if PRE_1_37_1
                return SongCore.Collections.RetrieveDifficultyData(map)
                    ?.additionalDifficultyData
                    ._requirements
                    .Any(requirement) == true;
#elif PRE_1_40_8
                return map != null && SongCore.Collections.RetrieveDifficultyData(map, beatmapKey)
                    ?.additionalDifficultyData
                    ._requirements
                    .Any(requirement) == true;
#else
                return SongCore.Collections.GetCustomLevelSongDifficultyData(beatmapKey)
                    ?.additionalDifficultyData
                    ._requirements
                    .Any(requirement) == true;
#endif
            }
            catch
            {
                return false;
            }
        }
    }
}
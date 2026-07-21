// <copyright file="AddResistenciaMapPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the custom "Resistencia" map (Number 90): a flat, all-combat PvP field with a
/// spawn point and an M-key warp entry. The client side lives in Data\World91 (created
/// separately); this makes the map real on the server so players can enter it.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("6F3B0C2E-9A1D-4E7B-8C55-0D2A1E4F9B30")]
public class AddResistenciaMapPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Add Resistencia Map";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the custom 'Resistencia' map (Number 90) with a spawn point and a warp entry.";

    /// <summary>
    /// The server map number of the new map.
    /// </summary>
    private const byte MapNumber = 90;

    /// <summary>
    /// The warp index. Must match the entry in the client's movereq_*.bmd so the M-key
    /// warp reaches this map.
    /// </summary>
    private const int WarpIndex = 90;

    private const string MapName = "Resistencia";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddResistenciaMap;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 07, 15, 00, 00, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        if (gameConfiguration.Maps.Any(m => m.Number == MapNumber))
        {
            // Already added - nothing to do.
            return;
        }

        var map = context.CreateNew<GameMapDefinition>();
        map.Number = MapNumber;
        map.Name = MapName;
        map.ExpMultiplier = 1;

        // Flat, all-combat terrain: a 3-byte header followed by 65536 walkable (0)
        // tiles - none of them safezone. Same bytes as the generated server_terrain.att.
        var terrain = new byte[3 + (256 * 256)];
        terrain[0] = 0;
        terrain[1] = 255;   // width
        terrain[2] = 255;   // height
        map.TerrainData = terrain;

        // Spawn area at (10,10) - a small rectangle so players don't stack on one tile.
        var spawn = context.CreateNew<ExitGate>();
        spawn.Map = map;
        spawn.X1 = 10;
        spawn.Y1 = 10;
        spawn.X2 = 14;
        spawn.Y2 = 14;
        spawn.Direction = Direction.South;
        spawn.IsSpawnGate = true;
        map.ExitGates.Add(spawn);

        // This map has no safezone, so respawn-after-death goes to Lorencia (Number 0).
        map.SafezoneMap = gameConfiguration.Maps.FirstOrDefault(m => m.Number == 0);

        gameConfiguration.Maps.Add(map);

        // Host the map on every game server (the default config hosts all maps).
        var serverConfigurations = await context.GetAsync<GameServerConfiguration>().ConfigureAwait(false);
        foreach (var serverConfiguration in serverConfigurations)
        {
            if (!serverConfiguration.Maps.Contains(map))
            {
                serverConfiguration.Maps.Add(map);
            }
        }

        // M-key warp entry. The client's movereq must use the same Index (90).
        if (gameConfiguration.WarpList.All(w => w.Index != WarpIndex))
        {
            var warp = context.CreateNew<WarpInfo>();
            warp.Index = WarpIndex;
            warp.Name = MapName;
            warp.Costs = 0;
            warp.LevelRequirement = 1;
            warp.Gate = spawn;
            gameConfiguration.WarpList.Add(warp);
        }
    }
}

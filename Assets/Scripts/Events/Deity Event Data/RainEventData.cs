using System.Collections.Generic;
using UnityEngine;
using Assets.Scripts.Environment;

public class RainEventData
{
    private List<Tile> tiles;

    public List<Tile> Tiles => tiles;

    public RainEventData(List<Tile> tiles)
    {
        this.tiles = tiles;
    }
}

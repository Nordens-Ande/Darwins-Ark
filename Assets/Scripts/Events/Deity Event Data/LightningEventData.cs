using UnityEngine;
using Assets.Scripts.Environment;
using System.Collections.Generic;

public class LightningEventData
{
    private Tile tile;
    private bool mainLightning;

    public Tile Tile => tile;
    public bool MainLightning => mainLightning;

    public LightningEventData(Tile tile, bool mainLightning)
    {
        this.tile = tile;
        this.mainLightning = mainLightning;
    }
}

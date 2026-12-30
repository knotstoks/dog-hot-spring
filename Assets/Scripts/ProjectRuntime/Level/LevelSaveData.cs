using System.Collections.Generic;
using ProjectRuntime.Gameplay;
using UnityEngine;

namespace ProjectRuntime.Level
{
    public struct LevelSaveData
    {
        public int GridHeight { get; set; }
        public int GridWidth { get; set; }
        public List<Vector2Int> LockedTiles { get; set; }
        public List<TileSaveData> TileSaveDatas { get; set; }
        public List<AnimalSaveData> AnimalSaveDatas { get; set; }
        public List<QueueSaveData> QueueTileSaveDatas { get; set; }
        public List<IceTileSaveData> IceTileSaveDatas { get; set; }
        public List<EmptyTileSaveData> EmptyTileSaveDatas { get; set; }
        public List<AxisAlignSaveData> AxisAlignSaveDatas { get; set; }
        public List<FogTileSaveData> FogTileSaveDatas { get; set; }
        public List<BathLinkSaveData> BathLinks { get; set; }

        public LevelSaveData(int gridHeight, int gridWidth, List<Vector2Int> lockedTiles, List<TileSaveData> tileSaveDatas, List<AnimalSaveData> animalSaveDatas,
            List<QueueSaveData> queueSaveDatas, List<IceTileSaveData> iceSaveDatas, List<EmptyTileSaveData> emptyTileSaveDatas, List<AxisAlignSaveData> axisAlignSaveDatas,
            List<FogTileSaveData> fogTileSaveDatas, List<BathLinkSaveData> bathLinks)
        {
            this.GridHeight = gridHeight;
            this.GridWidth = gridWidth;
            this.LockedTiles = lockedTiles;
            this.TileSaveDatas = tileSaveDatas;
            this.AnimalSaveDatas = animalSaveDatas;
            this.QueueTileSaveDatas = queueSaveDatas;
            this.IceTileSaveDatas = iceSaveDatas;
            this.EmptyTileSaveDatas = emptyTileSaveDatas;
            this.AxisAlignSaveDatas = axisAlignSaveDatas;
            this.FogTileSaveDatas = fogTileSaveDatas;
            this.BathLinks = bathLinks;
        }
    }

    // Column O uses the same bottom-left (row, column) anchors as the bath entries.
    public readonly struct BathLinkSaveData
    {
        public Vector2Int FirstYX { get; }
        public Vector2Int SecondYX { get; }

        public BathLinkSaveData(Vector2Int firstYX, Vector2Int secondYX)
        {
            this.FirstYX = firstYX;
            this.SecondYX = secondYX;
        }

        public static List<BathLinkSaveData> Parse(string value, int height, int width)
        {
            var links = new List<BathLinkSaveData>();
            var used = new HashSet<Vector2Int>();
            var offset = 0;
            while (offset < value.Length)
            {
                var end = value.IndexOf(')', offset);
                if (value[offset] != '(' || end < 0)
                {
                    throw new System.FormatException($"Invalid bath links '{value}'. Expected (row:col:row:col).");
                }

                var fields = value.Substring(offset + 1, end - offset - 1).Split(':');
                if (fields.Length != 4)
                {
                    throw new System.FormatException($"Invalid bath links '{value}'. Expected (row:col:row:col).");
                }

                var first = new Vector2Int(int.Parse(fields[0]), int.Parse(fields[1]));
                var second = new Vector2Int(int.Parse(fields[2]), int.Parse(fields[3]));
                if (!InBounds(first) || !InBounds(second) || !used.Add(first) || !used.Add(second))
                {
                    throw new System.FormatException($"Out-of-bounds or repeated bath anchor in '{value}'.");
                }

                links.Add(new BathLinkSaveData(first, second));
                offset = end + 1;
            }

            return links;

            bool InBounds(Vector2Int anchor) => anchor.x >= 1 && anchor.x <= height && anchor.y >= 1 && anchor.y <= width;
        }
    }

    public struct TileSaveData
    {
        public int TileId { get; set; }
        public TileColor TileColor { get; set; }
        public Vector2Int TileYX { get; set; }
        public int DropsLeft { get; set; }

        public TileSaveData(int tileId, TileColor tileColor, Vector2Int tileYX, int dropsLeft)
        {
            this.TileId = tileId;
            this.TileColor = tileColor;
            this.TileYX = tileYX;
            this.DropsLeft = dropsLeft;
        }
    }

    public struct AnimalSaveData
    {
        public TileColor AnimalColor { get; set; }
        public Vector2Int TileYX { get; set; }

        public AnimalSaveData(TileColor tileColor, Vector2Int tileYX)
        {
            this.AnimalColor = tileColor;
            this.TileYX = tileYX;
        }
    }

    public struct QueueSaveData
    {
        public Vector2Int TileYX { get; set; }
        public QueueTileDirection FacingDirection { get; set; }
        public Queue<TileColor> QueueColours { get; set; }

        public QueueSaveData(Vector2Int tileYX, QueueTileDirection facingDirection, Queue<TileColor> queueColours)
        {
            this.TileYX = tileYX;
            this.FacingDirection = facingDirection;
            this.QueueColours = queueColours;
        }
    }

    public struct IceTileSaveData
    {
        public int TileId { get; set; }
        public TileColor TileColor { get; set; }
        public Vector2Int TileYX { get; set; }
        public int DropsLeft { get; set; }
        public int IceCracksLeft { get; set; }

        public IceTileSaveData(int tileId, TileColor tileColor, Vector2Int tileYX, int dropsLeft, int iceCracksLeft)
        {
            this.TileId = tileId;
            this.TileColor = tileColor;
            this.TileYX = tileYX;
            this.DropsLeft = dropsLeft;
            this.IceCracksLeft = iceCracksLeft;
        }
    }

    public struct EmptyTileSaveData
    {
        public int TileId { get; set; }
        public Vector2Int TileYX { get; set; }

        public EmptyTileSaveData(int tileId, Vector2Int tileYX)
        {
            this.TileId = tileId;
            this.TileYX = tileYX;
        }
    }

    public struct AxisAlignSaveData
    {
        public int TileId { get; set; }
        public TileColor TileColor { get; set; }
        public Vector2Int TileYX { get; set; }
        public int DropsLeft { get; set; }
        public AxisAlignEnum AxisAlignEnum { get; set; }

        public AxisAlignSaveData(int tileId, TileColor tileColor, Vector2Int tileYX, int dropsLeft, AxisAlignEnum axisAlignEnum)
        {
            this.TileId = tileId;
            this.TileColor = tileColor;
            this.TileYX = tileYX;
            this.DropsLeft = dropsLeft;
            this.AxisAlignEnum = axisAlignEnum;
        }
    }

    public struct FogTileSaveData
    {
        public int TileId { get; set; }
        public TileColor TileColor { get; set; }
        public Vector2Int TileYX { get; set; }
        public int DropsLeft { get; set; }
        public int FogDropsLeft { get; set; }

        public FogTileSaveData(int tileId, TileColor tileColor, Vector2Int tileYX, int dropsLeft, int fogDropsLeft)
        {
            this.TileId = tileId;
            this.TileColor = tileColor;
            this.TileYX = tileYX;
            this.DropsLeft = dropsLeft;
            this.FogDropsLeft = fogDropsLeft;
        }
    }
}

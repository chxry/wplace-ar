// todo refresh textures on timer

using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.ARKit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class TileManager : MonoBehaviour
{
    const int TILE_SIZE = 1000;
    const int ZOOM = 11;
    const double WORLD = TILE_SIZE * (1 << ZOOM);
    const double LATITUDE_CUTOFF = 85.051129;
    const double EARTH_CIRCUMFERENCE = 40075016.686;

    public Shader shader;
    public Transform tileRoot;

    GeoManager geoManager;
    Mesh tileMesh;
    Dictionary<(int, int), GameObject> activeTiles = new Dictionary<(int, int), GameObject>();

    void Start()
    {
        AlignHeading();
        geoManager = GetComponent<GeoManager>();
        tileMesh = CreateTileMesh();
        geoManager.OnLocationChanged += HandleLocationChanged;
    }

    void HandleLocationChanged(double latitude, double longitude)
    {
        WplaceCoord coord = CoordToWplace(latitude, longitude);
        float pixelSize = (float)(EARTH_CIRCUMFERENCE * Math.Cos(latitude * Math.PI / 180.0) / WORLD);

        HashSet<(int, int)> newTiles = new HashSet<(int, int)>();
        int radius = 2;
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                int tileX = coord.tileX + dx;
                int tileY = coord.tileY + dy;
                float worldX = (-coord.pixelX + dx * TILE_SIZE) * pixelSize;
                float worldZ = (coord.pixelY - (dy + 1) * TILE_SIZE) * pixelSize;
                newTiles.Add((tileX, tileY));

                if (activeTiles.ContainsKey((tileX, tileY)))
                {
                    GameObject tile = activeTiles[(tileX, tileY)];
                    tile.transform.localPosition = new Vector3(worldX, 0, worldZ);
                    tile.transform.localScale = new Vector3(pixelSize, 1, pixelSize);
                }
                else
                {
                    StartCoroutine(LoadTile(tileX, tileY, worldX, worldZ, pixelSize));
                }
            }
        }

        foreach ((int, int) tile in activeTiles.Keys.Except(newTiles).ToList())
        {
            Destroy(activeTiles[tile]);
            activeTiles.Remove(tile);
        }
    }

    IEnumerator LoadTile(int tileX, int tileY, float worldX, float worldZ, float pixelSize)
    {
        UnityWebRequest uwr = UnityWebRequestTexture.GetTexture($"https://backend.wplace.live/files/s0/tiles/{tileX}/{tileY}.png");
        yield return uwr.SendWebRequest();

        if (uwr.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"error fetching tile ({tileX}, {tileY}): {uwr.error}");
            yield break;
        }

        Texture2D texture = DownloadHandlerTexture.GetContent(uwr);
        texture.filterMode = FilterMode.Point;

        Material material = new Material(shader);
        material.mainTexture = texture;

        GameObject plane = new GameObject($"Tile_{tileX}_{tileY}");
        plane.transform.SetParent(tileRoot, false);
        plane.transform.localPosition = new Vector3(worldX, 0, worldZ);
        plane.transform.localScale = new Vector3(pixelSize, 1, pixelSize);

        MeshFilter mf = plane.AddComponent<MeshFilter>();
        MeshRenderer mr = plane.AddComponent<MeshRenderer>();
        mf.mesh = tileMesh;
        mr.material = material;

        activeTiles[(tileX, tileY)] = plane;
    }

    struct WplaceCoord
    {
        public int tileX, tileY, pixelX, pixelY;
    }

    WplaceCoord CoordToWplace(double lat, double lon)
    {
        double x = (lon + 180.0) / 360.0 * WORLD;

        double a = Math.Clamp(lat, -LATITUDE_CUTOFF, LATITUDE_CUTOFF) * Math.PI / 180.0;
        double y = (1.0 - Math.Log(Math.Tan(a) + 1.0 / Math.Cos(a)) / Math.PI) / 2.0 * WORLD;

        int tileX = (int)Math.Floor(x / TILE_SIZE);
        int tileY = (int)Math.Floor(y / TILE_SIZE);

        int pixelX = (int)Math.Floor(x) - tileX * TILE_SIZE;
        int pixelY = (int)Math.Floor(y) - tileY * TILE_SIZE;

        return new WplaceCoord { tileX = tileX, tileY = tileY, pixelX = pixelX, pixelY = pixelY };
    }

    Mesh CreateTileMesh()
    {
        Mesh mesh = new Mesh();
        mesh.vertices = new Vector3[]
        {
            new Vector3(0, 0, 0),
            new Vector3(TILE_SIZE, 0, 0),
            new Vector3(0, 0, TILE_SIZE),
            new Vector3(TILE_SIZE, 0, TILE_SIZE)

        };
        mesh.uv = new Vector2[]
        {
            new Vector2(0,0),
            new Vector2(1,0),
            new Vector2(0,1),
            new Vector2(1,1),

        };
        mesh.triangles = new int[]
        {
            0,1,2,
            1,3,2
        };
        mesh.RecalculateNormals();
        return mesh;
    }

    void AlignHeading()
    {
        List<XRSessionSubsystem> subsystems = new List<XRSessionSubsystem>();
        SubsystemManager.GetSubsystems(subsystems);
        ARKitSessionSubsystem arkitSubsystem = subsystems.OfType<ARKitSessionSubsystem>().FirstOrDefault();
        if (arkitSubsystem == null)
        {
            Debug.LogWarning("ARKitSessionSubsystem not found, could not align");
            return;
        }
        arkitSubsystem.requestedWorldAlignment = ARWorldAlignment.GravityAndHeading;
    }
}

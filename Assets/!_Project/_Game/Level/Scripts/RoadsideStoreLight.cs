using UnityEngine;

// The full store's own light for Codex's art (the full-store art plan, M3): the light bake and the
// two reflections Codex takes over the whole store (docs/agents/art/M3_BRIEF.md, step 8). The
// importer puts this on Prefabs/Building.prefab, so the pictures travel with the building into a
// build made with -kehai-art roadside. StoreRoadside lights the building, the gondolas, the
// modules and the products with them; the mini store keeps its own (Illumination.png and the rest).
public sealed class RoadsideStoreLight : MonoBehaviour
{
    public const string Irradiance = "Illumination_Store.png";
    public const string ShopReflection = "ReflectionShop_Store.png";
    public const string RoadReflection = "ReflectionRoad_Store.png";

    public Texture2D irradiance, shopReflection, roadReflection;

    public bool Complete => irradiance != null && shopReflection != null && roadReflection != null;
}

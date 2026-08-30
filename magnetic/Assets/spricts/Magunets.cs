using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Magunets
{
    public GameObject MagunetPrefab;
    public float power;
    public float arondPower;
    public float drag;
    public float mass;
    public float angularDrag;
    public Material magunetMaterial;
    public Material ClearMaterial;
    public Magunets(float power, float arondPower, float drag, float mass, float angularDrag, Material magunetMaterial, GameObject magunetPrefab, Material clearMaterial)
    {
        this.MagunetPrefab = magunetPrefab;
        this.power = power;
        this.arondPower = arondPower;
        // 引数を無視すると磁石ごとの物理設定が反映されないため、そのまま保持します。
        this.drag = drag;
        this.mass = mass;
        this.angularDrag = angularDrag;
        this.magunetMaterial = magunetMaterial;
        this.ClearMaterial = clearMaterial;
    }
}

using System;
using System.Data;
using JetBrains.Annotations;
using UnityEngine;

[Serializable]
public struct Consideration {

    public string Key;
    public AnimationCurve Curve;
    public float Weight;
}
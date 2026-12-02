using Camera2.JsonConverter;
using Newtonsoft.Json;
using UnityEngine;

namespace Camera2.MovementScript;

public class ScriptRandomPosition
{
    public bool Enabled { get; set; } = false;
    
    public bool FollowRotation { get; set; } = false;
    
    [JsonConverter(typeof(Vector3Converter))]
    public Vector3 Boundary { get; set; } = Vector3.zero;
}
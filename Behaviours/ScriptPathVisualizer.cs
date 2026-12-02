using System;
using System.Collections.Generic;
using Camera2.Extensions;
using Camera2.MovementScript;
using UnityEngine;
using UnityEngine.Rendering;

namespace Camera2.Behaviours;

internal class ScriptPathVisualizer : MonoBehaviour
{
    private const float PathWidth = 0.02f;
    private const float ArrowLength = 0.4f;
    private const float ArrowShaftWidth = 0.02f;
    private const float ArrowHeadWidth = 0.09f;
    private const float ArrowHeadStart = 0.65f;
    private const float ArrowHeadFull = 0.7f;
    private const float SelectedArrowScale = 1.6f;

    private static readonly Color ColorPathStart = new Color(0.2f, 1f, 0.3f, 0f);

    private static readonly Color ColorPathEnd = new Color(1f, 0.3f, 0.2f, 0f);

    //private static readonly Color ColorLoop = new Color(0.45f, 0.45f, 0.45f, 0f);
    private static readonly Color ColorArrow = new Color(1f, 1f, 1f, 0f);
    private static readonly Color ColorArrowSelected = new Color(1f, 0.9f, 0.1f, 0f);
    private static readonly Color ColorRandomCubeNormal = new Color(0.1f, 0.25f, 0.4f, 0f);
    private static readonly Color ColorRandomCubeSelected = new Color(0.4f, 0.2f, 0.4f, 0f);
    private static readonly Color ColorRandomCubeWireFrame = new Color(.1f, .4f, .4f, 0f);

    private static readonly Vector3 MinCubeSize = new Vector3(0.04f, 0.04f, 0.04f);

    private static readonly AnimationCurve ArrowWidth = new AnimationCurve(
        new Keyframe(0f, ArrowShaftWidth),
        new Keyframe(ArrowHeadStart, ArrowShaftWidth),
        new Keyframe(ArrowHeadFull, ArrowHeadWidth),
        new Keyframe(1f, 0f)
    );
    
    // a wireframe cube... what the heck am I doing with my life?
    private static readonly Vector3[] CubeCorners =                                                                                                                                                                                       
    [                                                                                                                                                                                                                                     
        new Vector3(1, 1, 1), new Vector3(-1, 1, 1), new Vector3(-1, 1, -1), new Vector3(1, 1, -1),                                                                                                                                       
        new Vector3(1, 1, 1), new Vector3(1, -1, 1), new Vector3(-1, -1, 1), new Vector3(-1, 1, 1),                                                                                                                                       
        new Vector3(-1, -1, 1), new Vector3(-1, -1, -1), new Vector3(-1, 1, -1), new Vector3(-1, -1, -1),                                                                                                                                 
        new Vector3(1, -1, -1), new Vector3(1, 1, -1), new Vector3(1, -1, -1), new Vector3(1, -1, 1)                                                                                                                                      
    ];   

    private static Material _material;
    private static Material _materialCube;
    private static Material _materialCubeSelected;

    // ignore stuff in editor cam
    private readonly List<Renderer> _lines = new List<Renderer>();
    
    // real renderers
    private readonly List<LineRenderer> _arrows = new List<LineRenderer>();
    private readonly List<LineRenderer> _cubeRaster = new List<LineRenderer>();
    private readonly List<MeshRenderer> _cubes = new List<MeshRenderer>();

    private LineRenderer _path;

    //private LineRenderer _loopSegment;
    private Camera _hiddenFrom;

    internal static ScriptPathVisualizer Create(Cam2 editorCam)
    {
        var visualizer = new GameObject("Cam2_ScriptPath").AddComponent<ScriptPathVisualizer>();
        visualizer.transform.SetParent(editorCam.transform, false);
        visualizer._hiddenFrom = editorCam.Camera;

        return visualizer;
    }

    internal void Show(Script script, int selectedIndex)
    {
        var count = script?.Frames.Count ?? 0;

        _material ??= CreateMaterial(ColorArrow);
        _materialCube ??= CreateMaterial(ColorRandomCubeNormal, BlendMode.One, CullMode.Back, 0);
        _materialCubeSelected ??= CreateMaterial(ColorRandomCubeSelected, BlendMode.One, CullMode.Back, 0);

        _path ??= CreateLine("Path", PathWidth);
        _path.gameObject.SetActive(count >= 2);

        if (count >= 2)
        {
            _path.positionCount = count;
            for (var i = 0; i < count; i++)
            {
                _path.SetPosition(i, script.Frames[i].Position);
            }

            _path.startColor = ColorPathStart;
            _path.endColor = ColorPathEnd;
        }

        /*
        var showLoop = count >= 2 && script.Loop && script.Frames[0].Duration > 0f;
        _loopSegment ??= CreateLine("Loop", PathWidth * 0.6f);
        _loopSegment.gameObject.SetActive(showLoop);
        if (showLoop)
        {
            _loopSegment.positionCount = 2;
            _loopSegment.SetPosition(0, script.Frames[count - 1].Position);
            _loopSegment.SetPosition(1, script.Frames[0].Position);
            _loopSegment.startColor = _loopSegment.endColor = ColorLoop;
        }
        */

        Resize(_arrows, count, CreateArrow);
        Resize(_cubeRaster, count, CreateCubeRaster);
        Resize(_cubes, count, CreateCube);

        for (var i = 0; i < count; i++)
        {
            var frame = script.Frames[i];
            var isSelected = i == selectedIndex;

            // arrow
            var arrow = _arrows[i];
            var scale = isSelected ? SelectedArrowScale : 1f;
            var direction = frame.Rotation * Vector3.forward * (ArrowLength * scale);

            arrow.SetPosition(0, frame.Position);
            arrow.SetPosition(1, frame.Position + (direction * ArrowHeadStart));
            arrow.SetPosition(2, frame.Position + (direction * ArrowHeadFull));
            arrow.SetPosition(3, frame.Position + direction);
            arrow.widthMultiplier = scale;
            arrow.startColor = arrow.endColor = isSelected ? ColorArrowSelected : ColorArrow;

            // pos cube
            var cube = _cubes[i];
            cube.gameObject.SetActive(frame.RandomPosition.Enabled);
            cube.transform.localPosition = frame.Position;
            cube.transform.localScale = Vector3.Max(frame.RandomPosition.Boundary, MinCubeSize);
            cube.transform.localEulerAngles = frame.RandomPosition.FollowRotation ? frame.RotationEuler : Vector3.zero;
            cube.sharedMaterial = isSelected ? _materialCubeSelected : _materialCube;

            // cube raster
            var raster = _cubeRaster[i];
            raster.gameObject.SetActive(frame.RandomPosition.Enabled);
            if (!frame.RandomPosition.Enabled)
            {
                continue;
            }

            raster.startColor = isSelected ? ColorArrowSelected : ColorRandomCubeWireFrame;
            raster.endColor = isSelected ? ColorArrowSelected : ColorRandomCubeWireFrame;

            var delta = Vector3.Max(frame.RandomPosition.Boundary, MinCubeSize).FromAbsoluteToMiddlePoint();
            var rotation = frame.RandomPosition.FollowRotation ? frame.Rotation : Quaternion.identity;
            
            for (var x = 0; x < CubeCorners.Length; x++)
            {
                raster.SetPosition(x, frame.Position + (rotation * Vector3.Scale(CubeCorners[x], delta)));
            }
        }
    }

    private LineRenderer CreateLine(string lineName, float width)
    {
        var line = CreateLineRenderer(lineName, width);
        _lines.Add(line);

        return line;
    }

    private LineRenderer CreateCubeRaster()
    {
        var line = CreateLine("CubeRaster", PathWidth / 2);
        line.positionCount = CubeCorners.Length;
        line.startColor = ColorRandomCubeWireFrame;
        line.endColor = ColorRandomCubeWireFrame;

        return line;
    }

    private LineRenderer CreateLineRenderer(string lineName, float width)
    {
        var line = new GameObject(lineName).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.sharedMaterial = _material;
        line.useWorldSpace = false;
        line.widthMultiplier = width;
        line.numCornerVertices = 4;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;

        return line;
    }

    private LineRenderer CreateArrow()
    {
        var arrow = CreateLine("Arrow", 1f);
        arrow.widthCurve = ArrowWidth;
        arrow.positionCount = 4;
        return arrow;
    }

    private MeshRenderer CreateCube()
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.SetParent(transform, false);
        cube.transform.localPosition = Vector3.zero;
        cube.transform.localScale = Vector3.zero;
        var renderer = cube.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = _materialCube;
        var collider = cube.GetComponent<BoxCollider>();
        collider.enabled = false;
        
        _lines.Add(renderer);
        
        return renderer;
    }

    private static Material CreateMaterial(Color color, BlendMode dstBlend = BlendMode.Zero, CullMode cull = CullMode.Off, int zWrite = 1)
    {
        var shader = Shader.Find("Hidden/Internal-Colored");
        if (shader == null)
        {
            return new Material(Plugin.ShaderVolumetricBlit);
        }

        var material = new Material(shader);
        material.SetInt("_SrcBlend", (int)BlendMode.One);
        material.SetInt("_DstBlend", (int)dstBlend);
        material.SetInt("_Cull", (int)cull);
        material.SetInt("_ZWrite", zWrite);
        material.color = color;

        return material;
    }

    private void OnEnable()
    {
        Camera.onPreCull += HandlePreCull;
        Camera.onPostRender += HandlePostRender;
    }

    private void OnDisable()
    {
        Camera.onPreCull -= HandlePreCull;
        Camera.onPostRender -= HandlePostRender;
    }

    private void HandlePreCull(Camera renderingCamera)
    {
        if (renderingCamera == _hiddenFrom)
        {
            SetLinesEnabled(false);
        }
    }

    private void HandlePostRender(Camera renderingCamera)
    {
        if (renderingCamera == _hiddenFrom)
        {
            SetLinesEnabled(true);
        }
    }

    private void SetLinesEnabled(bool isEnabled)
    {
        foreach (var line in _lines)
        {
            line.enabled = isEnabled;
        }
    }

    private static void Resize<T>(List<T> list, int count, Func<T> create) where T : Component
    {
        while (list.Count < count)
        {
            list.Add(create());
        }

        for (var i = 0; i < list.Count; i++)
        {
            list[i].gameObject.SetActive(i < count);
        }
    }
}
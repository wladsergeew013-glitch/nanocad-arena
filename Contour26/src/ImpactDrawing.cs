namespace CadDustLab;

public static class ImpactDrawing
{
    // Two short strokes in the hit surface plane, with the same BSP occlusion as actors.
    public static IEnumerable<Patch> Cross(Impact impact)
    {
        var normal=impact.Normal.Length>.5?impact.Normal.Unit:new V(0,0,1);
        var tangent=(Math.Abs(normal.Z)>.9?new V(1,0,0):new V(0,0,1).Cross(normal)).Unit;
        var vertical=normal.Cross(tangent).Unit;
        var center=impact.Position+normal*.15;
        foreach(var direction in new[]{(tangent+vertical).Unit,(tangent-vertical).Unit})
        {
            var side=normal.Cross(direction)*.22;
            var a=center-direction*2.5;var b=center+direction*2.5;
            yield return new(new[]{a-side,b-side,b+side,a+side},DraftGeometry.White,FaceId:-9000);
        }
    }
}

using RoomSiege.Scan;
using UnityEngine;

namespace RoomSiege.Towers
{
    public static class SpatialPlacementRules
    {
        // Project a real hand onto a nearby supported horizontal surface. A distant
        // floor on another level must never capture a release through a table.
        public static bool TryUnderHand(GridModel grid,Vector3 position,out GridCell cell)
        {
            cell=default;
            if(grid==null||!RoomSiege.UI.WorldPanelMotion.Valid(position))return false;
            float best=float.PositiveInfinity;
            foreach(var candidate in grid.PlaceableCells)
            {
                float height=position.y-candidate.Center.y;
                if(height<-.08f||height>1.8f)continue;
                var delta=position-candidate.Center;
                float horizontal=delta.x*delta.x+delta.z*delta.z;
                if(horizontal>.27f*.27f)continue;
                float score=height+horizontal*.5f;
                if(score<best){best=score;cell=candidate;}
            }
            return best<float.PositiveInfinity;
        }

        public static float UprightYaw(Quaternion rotation,float fallback=0)
        {
            if(!RoomSiege.UI.WorldPanelMotion.Valid(new Pose(Vector3.zero,rotation)))return fallback;
            Vector3 forward=Vector3.ProjectOnPlane(rotation*Vector3.forward,Vector3.up);
            return forward.sqrMagnitude<.001f?fallback:Mathf.Repeat(Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg,360);
        }
    }
}

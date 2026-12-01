using UnityEngine;

// something thrown into a carrier that rides along until the carrier lets it out at a stop
public interface ICarrierRider
{
    // the carrier tipped it out onto the floor at this point
    void Release(Vector3 floorPoint);
}
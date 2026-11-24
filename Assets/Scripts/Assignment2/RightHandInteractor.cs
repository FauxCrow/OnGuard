using Oculus.Interaction.Input;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem.HID;
using UnityEngine.UIElements;
using Color = UnityEngine.Color;


public class RightHandInteractor : MonoBehaviour {


    public Transform wristTransform;
    [HideInInspector]
    public Ray ray;
    public float hitObjectCacheTime = 0.2f;
    private float hitObjectCacheTimer = 0.0f;
    private GameObject lastHitObject = null;
    public GameObject controllingObject = null;

    private void SetColor(Color color, GameObject target) {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null) {
            renderer.material.color = color;
        }
    }

    public void TriggerNonGrabbing() {
        if (isControling) {
            SetColor(Color.white, currentHitObject);
            currentHitObject = null;
            isControling = false;
            rayCylinder.SetActive(true);
        }

    }

    public GameObject rayCylinder;
    public float rayLength = 2.0f;


    public Transform grabPointTransform;
    public Vector3 GrabPoint {
        get {
            return grabPointTransform.position;
        }
    }
    public bool isControling = false;

    public Vector3 handOffset;

    public GameObject visualHand;

    public Vector3 hitPointOffset;

    private Quaternion OriginalObjectRotation;
    private Quaternion OriginalHandRotation;

    [HideInInspector]
    public GameObject currentHitObject;
    [HideInInspector]
    public Vector3 hitPoint;

    //  Task 1. Construct the ray
    public Ray ConstructRay(Transform wristTransform) {
        Vector3 position = wristTransform.position;
        Vector3 orientation = wristTransform.forward;

        return new Ray(position, orientation);
    }

    //  Task 2. Render the ray
    public void RenderRay(Ray ray, float rayLength) {

        // Step 1: Set the position of rayCylinder
        Vector3 endPoint = ray.origin + ray.direction * rayLength;
        Vector3 midPoint = (ray.origin + endPoint) / 2f;
        rayCylinder.transform.position = midPoint;

        // Step 2: Set cylinder’s local forward axis to align with ray.direction.
        rayCylinder.transform.up = ray.direction.normalized;

        // Step 3: Scale the cylinder along its length axis
        rayCylinder.transform.localScale = new Vector3(0.02f, rayLength/2, 0.02f);
        return;
    }

    //  Task 3. Intersection between the ray and a virtual object
    public bool CheckHit(Ray ray, float rayLength) {
        // Gathers all hits from the current ray object
        RaycastHit[] hits = Physics.RaycastAll(ray, rayLength);

        foreach (RaycastHit hit in hits) {
            GameObject hitObj = hit.collider.gameObject;

            if (hitObj.tag == "Interactable")
            {
                // Set global variables
                currentHitObject = hitObj;
                hitPoint = hit.point;

                // change object colour
                SetColor(Color.green, hitObj);

                return true;
            }
        }
        return false;

    }

    //  Task 4. Trigger object selection by closing your right hand
    public void TriggerGrabbing() {
        // Step 1: Check for intersection
        if (currentHitObject != null) {
            // Step 2: Update control state
            isControling = true;

            // Step 3: Provide visual feedback
            SetColor(Color.red, currentHitObject);

            // Step 4: Record initial orientations
            OriginalHandRotation = wristTransform.rotation;
            OriginalObjectRotation = currentHitObject.transform.rotation;
        }
        return;
    }

    //  Task 5. Manipulate the object by using your right hand (with closed fist)
    public Pose UpdateObjectPose(Vector3 CurrentGrabPoint, Vector3 ObjectOffset, Quaternion OriginalObjectRotation, Quaternion OriginalHandRotation, Quaternion CurrentHandRotation) {

        // Step 1: Calculate correct rotation of the object, using the different 
        Quaternion deltaChange = CurrentHandRotation * Quaternion.Inverse(OriginalHandRotation);
        Quaternion objectRotation = deltaChange * OriginalObjectRotation;

        // Step 2: Offset the position using delta change
        Vector3 objectPos = CurrentGrabPoint + (deltaChange * ObjectOffset);

        return new Pose(objectPos, objectRotation);

    }

    //  Task 6. Scaling
    public LeftHandInteractor leftHandInteractor;

    void Start() {
        SetColor(Color.blue, rayCylinder);
    }

    void Update() {
        if (isControling) {

            Vector3 currentGrabPoint = handOffset + GrabPoint;

            visualHand.transform.position = wristTransform.position + handOffset;
            visualHand.transform.rotation = wristTransform.rotation;
            Pose objPose = UpdateObjectPose(currentGrabPoint, hitPointOffset, OriginalObjectRotation, OriginalHandRotation, wristTransform.rotation);
            currentHitObject.transform.position = objPose.position;
            currentHitObject.transform.rotation = objPose.rotation;

        } else {
            visualHand.transform.position = wristTransform.position;
            visualHand.transform.rotation = wristTransform.rotation;
            ray = ConstructRay(wristTransform);
            RenderRay(ray, rayLength);

            if (CheckHit(ray, rayLength)) {
                // When the ray hits an object, reset the hit object cache timer and update the last hit object.
                hitObjectCacheTimer = hitObjectCacheTime;
                lastHitObject = currentHitObject;
                // Calculate the offset between the wrist and the grab point.
                handOffset = hitPoint - GrabPoint;
                // Calculate the offset between the hit point and the object's center.
                hitPointOffset = currentHitObject.transform.position - hitPoint;

            } else {
                // This part is to cache the last hit object for a short period of time to "remember" the object being pointed at.
                if (hitObjectCacheTimer > 0.0f) {
                    // The timer is still running, keep the last hit object as the current hit object.
                    hitObjectCacheTimer -= Time.deltaTime;
                    currentHitObject = lastHitObject;

                } else {
                    // The timer has expired, clear the last hit object and current hit object.
                    if (lastHitObject != null) {
                        SetColor(Color.white, lastHitObject);
                        lastHitObject = null;
                        handOffset = Vector3.zero;
                        hitPointOffset = Vector3.zero;
                    }
                    currentHitObject = null;
                    handOffset = Vector3.zero;
                }
            }
            foreach (GameObject obj in GameObject.FindGameObjectsWithTag("Interactable")) {
                if (obj != currentHitObject) {
                    SetColor(Color.white, obj);
                }
            }
        }
    }

    private void OnDrawGizmos() {
        Gizmos.color = Color.red;
        if (isControling && currentHitObject != null) {
            Gizmos.DrawLine(wristTransform.position, currentHitObject.transform.position);
        } else {
            Gizmos.DrawRay(ray.origin, ray.direction * rayLength);

        }
    }
}

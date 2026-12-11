using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace RoomSiege.UI
{
    // One pointer per hand. Pose and buttons always come from the SAME tracked OpenXR device.
    // The standard XRI module still owns hover, click, drag and grab event dispatch.
    [DefaultExecutionOrder(-20000)]
    public sealed class WorldInputPointer : MonoBehaviour
    {
        public XRRayInteractor Interactor { get; private set; }
        public bool Tracked { get; private set; }
        public bool PressedThisFrame { get; private set; }
        public int LastPressFrame { get; private set; } = -1;
        public XRDirectInteractor DirectInteractor { get; private set; }
        public static bool AnySpatialSelection
        {
            get
            {
                foreach(var pointer in pointers)
                    if(pointer!=null&&pointer.isActiveAndEnabled&&
                       (pointer.DirectInteractor!=null&&pointer.DirectInteractor.hasSelection||
                        pointer.Interactor!=null&&pointer.Interactor.hasSelection))return true;
                return false;
            }
        }
        private bool left, pressed, gripped;
        private static readonly HashSet<WorldInputPointer> pointers = new HashSet<WorldInputPointer>();
        public static bool TryAimForPhysical(Transform physicalHand,out Ray ray)
        {
            foreach(var pointer in pointers)
                if(pointer!=null&&pointer.Tracked&&pointer.DirectInteractor!=null&&pointer.DirectInteractor.transform==physicalHand)
                {ray=new Ray(pointer.transform.position,pointer.transform.forward);return true;}
            ray=default;return false;
        }
        private readonly UiPressGate uiGate = new UiPressGate();
        private bool deliveredPress;

        public static bool AnyPressHeld
        {
            get
            {
                foreach (var pointer in pointers)
                    if (pointer != null && pointer.isActiveAndEnabled && pointer.uiGate.IsHeld) return true;
                return Mouse.current?.leftButton.isPressed == true;
            }
        }

        public static void ConsumePagePress()
        {
            foreach (var pointer in pointers)
            {
                if (pointer == null) continue;
                pointer.uiGate.BlockUntilRelease();
                pointer.PressedThisFrame = false;
                if (pointer.press != null) SetReader(pointer.press, false, pointer.deliveredPress);
                pointer.deliveredPress = false;
            }
        }
        private int deviceId = -1;
        private string lastHit;
        private float nextHealth;
        private XRInputButtonReader press, grip;
        private XRInputButtonReader directGrip;
        private bool directWasPressed, rayWasGripped,nearPhysicalPressed,nearActionHeld;
        private LineRenderer line;
        private Material material;
        private readonly HandRayStabilizer stabilizer = new HandRayStabilizer();
        private Transform reticle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (SceneManager.GetActiveScene().name != "RoomSiege_Start") return;
            foreach (var ray in FindObjectsOfType<XRRayInteractor>())
                if (ray.GetComponent<WorldInputPointer>() == null) ray.gameObject.AddComponent<WorldInputPointer>();
        }

        private void Awake()
        {
            pointers.Add(this);
            Interactor = GetComponent<XRRayInteractor>();
            left = name.Contains("Left");
            var driver = GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            if (driver != null) driver.enabled = false;
            Interactor.enabled = false;
            press = new XRInputButtonReader("RoomSiege UI press", inputSourceMode: XRInputButtonReader.InputSourceMode.ManualValue);
            grip = new XRInputButtonReader("RoomSiege grab", inputSourceMode: XRInputButtonReader.InputSourceMode.ManualValue);
            Interactor.uiPressInput = press;
            Interactor.selectInput = grip;
            Interactor.enableUIInteraction = true;
            Interactor.maxRaycastDistance = 10f;
            Interactor.lineType = XRRayInteractor.LineType.StraightLine;
            // The near interactor uses the physical pinch/grip pose, never the aim ray pose.
            var near = new GameObject(left?"Left physical hand":"Right physical hand");
            near.SetActive(false);near.transform.SetParent(transform.parent,false);
            var volume=near.AddComponent<SphereCollider>();volume.radius=.055f;volume.isTrigger=true;
            DirectInteractor=near.AddComponent<XRDirectInteractor>();
            DirectInteractor.improveAccuracyWithSphereCollider=true;
            directGrip=new XRInputButtonReader("RoomSiege near pinch / grip",inputSourceMode:XRInputButtonReader.InputSourceMode.ManualValue);
            DirectInteractor.selectInput=directGrip;
            near.SetActive(true);DirectInteractor.enabled=false;
            material = new Material(Resources.Load<Shader>("RoomSiegeScanOverlay"));
            material.SetColor("_Color", Color.white);
            var visual = new GameObject("Visible MR pointer");
            visual.transform.SetParent(transform, false);
            line = visual.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = 2;
            line.startWidth = .0025f; line.endWidth = .001f;
            line.useWorldSpace = true; line.enabled = false;
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.name = "Aim landing reticle"; dot.transform.SetParent(visual.transform, false);
            if(Application.isPlaying)Destroy(dot.GetComponent<Collider>());else DestroyImmediate(dot.GetComponent<Collider>());
            dot.transform.localScale = Vector3.one * .009f;
            dot.GetComponent<Renderer>().sharedMaterial = material; reticle = dot.transform;
            dot.SetActive(false);
        }

        private void Update()
        {
            var device = FindDevice();
            Tracked = device != null;
            bool down = false, grab = false, nearTracked=false, nearGrab=false;
            if (Tracked)
            {
                var position = Control<Vector3Control>(device, "pointerPosition") ?? Control<Vector3Control>(device, "devicePosition");
                var rotation = Control<QuaternionControl>(device, "pointerRotation") ?? Control<QuaternionControl>(device, "deviceRotation");
                bool isHand = device.layout.Contains("HandInteraction") || Control<AxisControl>(device,"pinchValue") != null;
                float pinch = Value(device, "pinchValue");
                float activation = Control<AxisControl>(device,"pointerActivateValue") != null ?
                    Value(device,"pointerActivateValue") : pinch;
                down = isHand ? (Control<ButtonControl>(device,"pointerActivated")?.isPressed ?? activation > (pressed ? .45f : .75f)) :
                    Value(device,"trigger") > (pressed ? .35f : .65f) || Value(device,"triggerPressed") > .5f;
                grab = isHand ? pinch > (gripped ? .45f : .75f) :
                    Value(device,"grip") > (gripped ? .4f : .65f) || Value(device,"gripPressed") > .5f;
                var rawAim = new Pose(position.ReadValue(), rotation.ReadValue());
                var aimTracked = Control<ButtonControl>(device, "pointer/isTracked");
                Tracked = WorldPanelMotion.Valid(rawAim) && (aimTracked == null || aimTracked.isPressed);
                if (Tracked)
                {
                    var aim = stabilizer.Step(rawAim, Time.unscaledDeltaTime, isHand, down,
                        Interactor.TryGetCurrentUIRaycastResult(out _));
                    transform.localPosition = aim.position;
                    transform.localRotation = aim.rotation;
                }
                else stabilizer.Reset();
                var physicalPosition = isHand ? Control<Vector3Control>(device,"pinchPosition") : null;
                var physicalRotation = isHand ? Control<QuaternionControl>(device,"pinchRotation") : null;
                physicalPosition ??= Control<Vector3Control>(device,"devicePosition");
                physicalRotation ??= Control<QuaternionControl>(device,"deviceRotation");
                var pinchTracked = Control<ButtonControl>(device,"pinchPose/isTracked");
                bool physicalTracked = true;
                if(isHand && pinchTracked!=null && !pinchTracked.isPressed)
                {
                    physicalPosition=Control<Vector3Control>(device,"devicePosition");
                    physicalRotation=Control<QuaternionControl>(device,"deviceRotation");
                    physicalTracked=Control<ButtonControl>(device,"devicePose/isTracked")?.isPressed??false;
                }
                var physical = new Pose(physicalPosition?.ReadValue()??Vector3.zero,physicalRotation?.ReadValue()??default);
                nearTracked = physicalTracked && WorldPanelMotion.Valid(physical);
                if (nearTracked)
                { DirectInteractor.transform.localPosition = physical.position; DirectInteractor.transform.localRotation = physical.rotation; }
                // Hysteresis lets fingers relax fully without chattering between grab/release.
                float nearValue=Value(device,isHand?"pinchValue":"grip");
                nearGrab=nearTracked&&(isHand?nearValue>(nearPhysicalPressed?.45f:.75f)||grab:grab);
                if (deviceId != device.deviceId)
                {
                    deviceId = device.deviceId;
                    Debug.Log($"[RoomSiege.Input] {name} device={device.name} layout={device.layout} id={deviceId} aim={position.name}/{rotation.name} hand={isHand}");
                }
            }
            down &= Tracked; grab &= Tracked;
            if(device==null)stabilizer.Reset();
            if(DirectInteractor.enabled!=nearTracked)DirectInteractor.enabled=nearTracked;
            bool nearOwnsInput=nearTracked&&!Interactor.hasSelection&&(DirectInteractor.hasHover||DirectInteractor.hasSelection);
            bool foregroundUi=Interactor.TryGetCurrentUIRaycastResult(out var uiHit)&&
                (!Interactor.TryGetCurrent3DRaycastHit(out var worldHit)||uiHit.distance<worldHit.distance-.01f);
            bool rayGrab=grab&&!nearOwnsInput&&(!foregroundUi||Interactor.hasSelection);
            nearPhysicalPressed=nearGrab;
            if(!nearPhysicalPressed)nearActionHeld=false;
            if(nearOwnsInput&&nearGrab&&!directWasPressed&&!nearActionHeld&&!AnySpatialSelection)
                foreach(var hovered in DirectInteractor.interactablesHovered)
                {
                    var action=hovered.transform.GetComponent<IWorldNearAction>();
                    if(action!=null&&action.TryNearAction()){nearActionHeld=true;break;}
                }
            nearGrab&=!nearActionHeld;
            nearGrab&=!Interactor.hasSelection;
            SetReader(directGrip,nearGrab,directWasPressed);directWasPressed=nearGrab;
            if(nearOwnsInput||AnySpatialSelection||rayGrab&&Interactor.hasHover)uiGate.BlockUntilRelease();
            bool uiDown = uiGate.Update(down);
            PressedThisFrame = uiDown && !deliveredPress;
            if(PressedThisFrame)LastPressFrame=Time.frameCount;
            SetReader(press, uiDown, deliveredPress); SetReader(grip, rayGrab, rayWasGripped);rayWasGripped=rayGrab;
            deliveredPress = uiDown;
            if (down != pressed) Debug.Log($"[RoomSiege.Input] {name} press={down} tracked={Tracked} hit={lastHit ?? "none"} activate={(device!=null?Value(device,"pointerActivateValue"):0)} pinch={(device!=null?Value(device,"pinchValue"):0)}");
            pressed = down; gripped = grab;
            if (Interactor.enabled != Tracked) Interactor.enabled = Tracked;
            if (Time.unscaledTime >= nextHealth)
            {
                nextHealth = Time.unscaledTime + 5f;
                Debug.Log($"[RoomSiege.Input] {name} tracked={Tracked} devices={InputSystem.devices.Count} id={deviceId} uiModel={Interactor.TryGetUIModel(out _)} eventSystem={UnityEngine.EventSystems.EventSystem.current?.currentInputModule?.GetType().Name}");
                foreach(var input in InputSystem.devices)
                    if(input is XRController) Debug.Log($"[RoomSiege.Input] device={input.name} layout={input.layout} usages={string.Join(",",input.usages)} tracked={Value(input,"isTracked")} aimTracked={Value(input,"pointer/isTracked")} trigger={Value(input,"trigger")} pinch={Value(input,"pinchValue")}");
            }
        }

        private UnityEngine.InputSystem.InputDevice FindDevice()
        {
            UnityEngine.InputSystem.InputDevice candidate = null;
            foreach (var device in InputSystem.devices)
            {
                if (!(device is XRController) || !device.added) continue;
                bool matches = false;
                foreach (var usage in device.usages) if (usage == (left ? "LeftHand" : "RightHand")) matches = true;
                if (!matches) continue;
                var aimTracked = device.TryGetChildControl<ButtonControl>("pointer/isTracked");
                var tracked = aimTracked ?? device.TryGetChildControl<ButtonControl>("isTracked");
                if ((tracked == null || !tracked.isPressed) && Value(device,"isTracked") < .5f) continue;
                if (Control<Vector3Control>(device, "pointerPosition") == null && Control<Vector3Control>(device, "devicePosition") == null) continue;
                if (Control<QuaternionControl>(device, "pointerRotation") == null && Control<QuaternionControl>(device, "deviceRotation") == null) continue;
                if (device.deviceId == deviceId) return device;
                candidate = device;
            }
            return candidate;
        }
        private static T Control<T>(UnityEngine.InputSystem.InputDevice device, string path) where T : InputControl => device.TryGetChildControl<T>(path);
        private static float Value(UnityEngine.InputSystem.InputDevice device, string path) => Control<AxisControl>(device, path)?.ReadValue() ?? 0f;
        private static void SetReader(XRInputButtonReader reader, bool value, bool previous)
        {
            reader.manualPerformed = value; reader.manualValue = value ? 1f : 0f;
            if (value && !previous) reader.manualFramePerformed = Time.frameCount;
            if (!value && previous) reader.manualFrameCompleted = Time.frameCount;
        }
        private void LateUpdate()
        {
            line.enabled = Tracked&&!(DirectInteractor!=null&&(DirectInteractor.hasHover||DirectInteractor.hasSelection));
            if(reticle!=null)reticle.gameObject.SetActive(line.enabled);
            if (!Tracked) return;
            Vector3 end = transform.position + transform.forward * 3f;
            bool hit = Interactor.TryGetCurrentUIRaycastResult(out var result);
            if (hit) end = result.worldPosition;
            else if (Physics.Raycast(transform.position, transform.forward, out var physicsHit, 3f)) end = physicsHit.point;
            string target = hit ? result.gameObject.name : null;
            if (target != lastHit)
            {
                lastHit = target;
                var logTarget = string.IsNullOrEmpty(target) ? "none" : RoomSiege.Visuals.RoomSiegeLocalization.Translate(target);
                Debug.Log($"[RoomSiege.Input] {name} hover={logTarget}");
            }
            line.SetPosition(0, transform.position); line.SetPosition(1, end);
            if(reticle!=null){reticle.position=end;reticle.localScale=Vector3.one*(hit?.012f:.007f);}
            line.startColor = line.endColor = hit ? new Color(1f,.82f,.48f,.85f) : new Color(.31f,.85f,1f,.65f);
        }
        private void OnApplicationFocus(bool focus)
        {
            if (!focus) { stabilizer.Reset(); uiGate.Update(false); uiGate.BlockUntilRelease(); deliveredPress = false; pressed = gripped = rayWasGripped = directWasPressed = nearPhysicalPressed = nearActionHeld = false; if (press != null) SetReader(press, false, true); if (grip != null) SetReader(grip, false, true);if(directGrip!=null)SetReader(directGrip,false,true);if(DirectInteractor!=null)DirectInteractor.enabled=false; }
        }
        private void OnDestroy()
        {
            pointers.Remove(this);
            if(DirectInteractor!=null){if(Application.isPlaying)Destroy(DirectInteractor.gameObject);else DestroyImmediate(DirectInteractor.gameObject);}
            if(material!=null){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
        }
    }
}

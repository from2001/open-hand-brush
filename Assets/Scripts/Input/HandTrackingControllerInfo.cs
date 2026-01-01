// Copyright 2021 The Open Brush Authors
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;

namespace TiltBrush
{
    public class HandTrackingControllerInfo : UnityXRControllerInfo
    {
        private HandTrackingGestureRecognizer m_Recognizer;
        private UnityEngine.XR.InputDevice m_HandDevice;
        private bool m_IsLeftHand;

        public HandTrackingControllerInfo(BaseControllerBehavior behavior, bool isLeftHand)
            : base(behavior, isLeftHand)
        {
            m_IsLeftHand = isLeftHand;
            m_Recognizer = new HandTrackingGestureRecognizer(actionSet, isLeftHand, behavior.transform.parent);
        }

        protected override void Init()
        {
            if (m_IsLeftHand)
            {
                actionSet.HandTrackingLeft.Enable();
            }
            else
            {
                actionSet.HandTrackingRight.Enable();
            }

            actionSet.Brush.Disable();
            actionSet.Wand.Disable();

            InputDeviceCharacteristics chars = InputDeviceCharacteristics.HandTracking | (m_IsLeftHand ? InputDeviceCharacteristics.Left : InputDeviceCharacteristics.Right);
            var devices = new System.Collections.Generic.List<UnityEngine.XR.InputDevice>();
            InputDevices.GetDevicesWithCharacteristics(chars, devices);
            if (devices.Count > 0)
            {
                m_HandDevice = devices[0];
            }

            // Hide controller visuals as we don't have hand meshes yet
            HideControllerVisuals();
        }

        private void HideControllerVisuals()
        {
            var geometry = Behavior.ControllerGeometry;
            if (geometry != null)
            {
                if (geometry.MainMesh != null) geometry.MainMesh.enabled = false;
                if (geometry.TriggerMesh != null) geometry.TriggerMesh.enabled = false;
                if (geometry.LeftGripMesh != null) geometry.LeftGripMesh.enabled = false;
                if (geometry.RightGripMesh != null) geometry.RightGripMesh.enabled = false;
                if (geometry.OtherMeshes != null)
                {
                    foreach (var mesh in geometry.OtherMeshes)
                    {
                        if (mesh != null) mesh.enabled = false;
                    }
                }
            }
        }

        public override void Update()
        {
            base.Update();
            m_Recognizer.Update();
        }

        public override bool IsTrackedObjectValid
        {
            get => m_HandDevice.isValid; // Simplified check
            set { }
        }

        public Vector3 PinchPoint => m_Recognizer.GetPinchPoint();

        public override float GetTriggerRatio()
        {
            return m_Recognizer.GetPinchStrength();
        }

        public override float GetTriggerValue()
        {
            return m_Recognizer.GetPinchStrength();
        }

        public override float GetGripValue()
        {
            return m_Recognizer.GetGrabStrength();
        }

        public override bool GetVrInput(VrInput input)
        {
            switch (input)
            {
                case VrInput.Trigger:
                    return m_Recognizer.IsPinch();
                case VrInput.Grip:
                    return m_Recognizer.IsGrab();
                case VrInput.Button03: // Menu/App button
                    return m_Recognizer.IsPalmTapDown(); // Mapping Palm Tap to Menu
                // Map other inputs as needed
                case VrInput.Button01: // Undo?
                    return m_Recognizer.IsThumbsUpDown();
                case VrInput.Button02: // Redo?
                    return m_Recognizer.IsThumbsDownDown();
            }
            return false;
        }

        public override bool GetVrInputDown(VrInput input)
        {
            switch (input)
            {
                case VrInput.Trigger:
                    return m_IsLeftHand ? actionSet.HandTrackingLeft.Pinch.WasPressedThisFrame() : actionSet.HandTrackingRight.Pinch.WasPressedThisFrame();
                case VrInput.Grip:
                    return m_IsLeftHand ? actionSet.HandTrackingLeft.Grab.WasPressedThisFrame() : actionSet.HandTrackingRight.Grab.WasPressedThisFrame();
                case VrInput.Button03:
                    return m_Recognizer.IsPalmTapDown();
                case VrInput.Button01:
                    return m_Recognizer.IsThumbsUpDown();
                case VrInput.Button02:
                    return m_Recognizer.IsThumbsDownDown();
            }
            return false;
        }

        public override bool GetVrInputUp(VrInput input)
        {
             switch (input)
            {
                case VrInput.Trigger:
                    return m_IsLeftHand ? actionSet.HandTrackingLeft.Pinch.WasReleasedThisFrame() : actionSet.HandTrackingRight.Pinch.WasReleasedThisFrame();
                case VrInput.Grip:
                    return m_IsLeftHand ? actionSet.HandTrackingLeft.Grab.WasReleasedThisFrame() : actionSet.HandTrackingRight.Grab.WasReleasedThisFrame();
            }
            return false;
        }

        public override bool GetVrInputTouch(VrInput input)
        {
            // No touch sensors on hands usually, unless we map proximity.
            return false;
        }

        // Implement abstract members not fully covered by base if any (base covers most via virtual)
        // UnityXRControllerInfo implements them, so we override as needed.

        public override Vector2 GetPadValue() { return Vector2.zero; }
        public override Vector2 GetThumbStickValue() { return Vector2.zero; }
        public override Vector2 GetPadValueDelta() { return Vector2.zero; }
        public override float GetScrollXDelta() { return 0; }
        public override float GetScrollYDelta() { return 0; }
        public override void TriggerControllerHaptics(float seconds) { /* No haptics on hands */ }
    }
}

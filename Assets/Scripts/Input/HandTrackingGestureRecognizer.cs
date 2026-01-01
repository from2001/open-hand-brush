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
using UnityEngine.InputSystem;

namespace TiltBrush
{
    /// <summary>
    /// Helper class to recognize gestures from Input System actions or raw data.
    /// Currently wraps Input System actions for abstraction.
    /// </summary>
    public class HandTrackingGestureRecognizer
    {
        private UnityXRInputAction m_ActionSet;
        private bool m_IsLeftHand;
        private Transform m_TrackingOrigin;

        private bool m_IsPalmTapActive;
        private bool m_WasPalmTapActive;
        private bool m_IsThumbsUpActive;
        private bool m_WasThumbsUpActive;
        private bool m_IsThumbsDownActive;
        private bool m_WasThumbsDownActive;

        public HandTrackingGestureRecognizer(UnityXRInputAction actionSet, bool isLeftHand, Transform trackingOrigin)
        {
            m_ActionSet = actionSet;
            m_IsLeftHand = isLeftHand;
            m_TrackingOrigin = trackingOrigin;
        }

        public void Update()
        {
            m_WasPalmTapActive = m_IsPalmTapActive;
            m_WasThumbsUpActive = m_IsThumbsUpActive;
            m_WasThumbsDownActive = m_IsThumbsDownActive;

            m_IsPalmTapActive = CheckPalmTap();
            m_IsThumbsUpActive = CheckThumbsUp();
            m_IsThumbsDownActive = CheckThumbsDown();
        }

        private bool CheckPalmTap()
        {
            // Placeholder: "Palm Tap" (Menu) requires dual-hand data or complex IK not available here.
            // Fallback: Check if Palm is facing the headset (Menu gesture proxy).
            // Assuming 'Camera.main' is the headset.
            Pose palmPose = GetPalmPose();
            if (palmPose == Pose.identity) return false;

            var vrCamera = App.VrSdk.GetVrCamera();
            if (vrCamera == null) return false;

            Vector3 toHead = (vrCamera.transform.position - palmPose.position).normalized;
            // Check if Palm Up vector (+Y) aligns with vector to head
            return Vector3.Dot(palmPose.up, toHead) > 0.8f;
        }

        private bool CheckThumbsUp()
        {
            Pose palmPose = GetPalmPose();
            return Vector3.Dot(palmPose.up, Vector3.up) > 0.8f;
        }

        private bool CheckThumbsDown()
        {
            Pose palmPose = GetPalmPose();
            return Vector3.Dot(palmPose.up, Vector3.down) > 0.8f;
        }

        public bool IsPinch()
        {
            return GetPinchStrength() > 0.5f;
        }

        public float GetPinchStrength()
        {
            return m_IsLeftHand ? m_ActionSet.HandTrackingLeft.Pinch.ReadValue<float>() : m_ActionSet.HandTrackingRight.Pinch.ReadValue<float>();
        }

        public bool IsGrab()
        {
            return GetGrabStrength() > 0.5f;
        }

        public float GetGrabStrength()
        {
            return m_IsLeftHand ? m_ActionSet.HandTrackingLeft.Grab.ReadValue<float>() : m_ActionSet.HandTrackingRight.Grab.ReadValue<float>();
        }

        public bool IsPalmTapDown()
        {
            return m_IsPalmTapActive && !m_WasPalmTapActive;
        }

        public bool IsThumbsUpDown()
        {
            return m_IsThumbsUpActive && !m_WasThumbsUpActive;
        }

        public bool IsThumbsDownDown()
        {
            return m_IsThumbsDownActive && !m_WasThumbsDownActive;
        }

        public Pose GetPalmPose()
        {
            var poseAction = m_IsLeftHand ? m_ActionSet.HandTrackingLeft.PalmPose : m_ActionSet.HandTrackingRight.PalmPose;
            if (poseAction.activeControl != null)
            {
                var localPose = poseAction.ReadValue<Pose>();
                if (m_TrackingOrigin != null)
                {
                    return new Pose(
                        m_TrackingOrigin.TransformPoint(localPose.position),
                        m_TrackingOrigin.rotation * localPose.rotation
                    );
                }
                return localPose;
            }
            return Pose.identity;
        }

        public Vector3 GetPinchPoint()
        {
            // Calculate midpoint between Index Tip and Thumb Tip
            var indexTipAction = m_IsLeftHand ? m_ActionSet.HandTrackingLeft.IndexTip : m_ActionSet.HandTrackingRight.IndexTip;
            var thumbTipAction = m_IsLeftHand ? m_ActionSet.HandTrackingLeft.ThumbTip : m_ActionSet.HandTrackingRight.ThumbTip;

            var indexTipLocal = indexTipAction.ReadValue<Pose>().position;
            var thumbTipLocal = thumbTipAction.ReadValue<Pose>().position;

            // If values are zero (not tracked), return a fallback or zero.
            if (indexTipLocal == Vector3.zero && thumbTipLocal == Vector3.zero)
                return Vector3.zero;

            var midPointLocal = (indexTipLocal + thumbTipLocal) * 0.5f;

            if (m_TrackingOrigin != null)
            {
                return m_TrackingOrigin.TransformPoint(midPointLocal);
            }
            return midPointLocal;
        }
    }
}

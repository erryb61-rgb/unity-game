using UnityEngine;
using UnityEngine.XR;

namespace FujiBoxing
{
    /// <summary>Small PCVR adapter. All poses and velocities are in tracking-local metres.</summary>
    public static class LakeXRInput
    {
        public struct HandSample
        {
            public bool tracked;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 velocity;
            public bool hasVelocity;
            public bool menu;
            public bool trigger;
            public bool grip;
        }

        // Deliberately not based on isTracked: losing tracking must pause VR, not switch to desktop.
        public static bool HeadsetActive { get { return XRSettings.isDeviceActive; } }

        public static bool TryHead(out Vector3 position, out Quaternion rotation)
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            bool present;
            if (device.isValid && device.TryGetFeatureValue(CommonUsages.userPresence, out present) && !present)
            {
                position = Vector3.zero;
                rotation = Quaternion.identity;
                return false;
            }
            return TryPose(device, out position, out rotation);
        }

        public static bool TryHand(bool left, out HandSample sample)
        {
            var device = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
            sample = new HandSample { rotation = Quaternion.identity };
            if (!device.isValid) return false;
            sample.tracked = TryPose(device, out sample.position, out sample.rotation);
            // Buttons are still read during a tracking interruption so the pause menu stays usable.
            device.TryGetFeatureValue(CommonUsages.menuButton, out sample.menu);
            if (!device.TryGetFeatureValue(CommonUsages.triggerButton, out sample.trigger))
            {
                float trigger;
                sample.trigger = device.TryGetFeatureValue(CommonUsages.trigger, out trigger) && trigger > .65f;
            }
            if (!device.TryGetFeatureValue(CommonUsages.gripButton, out sample.grip))
            {
                float grip;
                sample.grip = device.TryGetFeatureValue(CommonUsages.grip, out grip) && grip > .65f;
            }
            sample.hasVelocity = sample.tracked && device.TryGetFeatureValue(CommonUsages.deviceVelocity, out sample.velocity);
            return sample.tracked;
        }

        static bool TryPose(InputDevice device, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            if (!device.isValid) return false;
            bool tracked;
            if (!device.TryGetFeatureValue(CommonUsages.isTracked, out tracked) || !tracked) return false;
            InputTrackingState state;
            if (device.TryGetFeatureValue(CommonUsages.trackingState, out state))
            {
                var required = InputTrackingState.Position | InputTrackingState.Rotation;
                if ((state & required) != required) return false;
            }
            return device.TryGetFeatureValue(CommonUsages.devicePosition, out position)
                && device.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation);
        }

        public static void Pulse(bool left, float amplitude, float duration)
        {
            var device = InputDevices.GetDeviceAtXRNode(left ? XRNode.LeftHand : XRNode.RightHand);
            HapticCapabilities capabilities;
            if (!device.isValid || !device.TryGetHapticCapabilities(out capabilities)
                || !capabilities.supportsImpulse || capabilities.numChannels == 0) return;
            device.SendHapticImpulse(0, Mathf.Clamp01(amplitude), Mathf.Clamp(duration, 0f, .3f));
        }

        public static void StopHaptics()
        {
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (left.isValid) left.StopHaptics();
            if (right.isValid) right.StopHaptics();
        }
        public static void StopHaptics(bool left)
        {
            var device=InputDevices.GetDeviceAtXRNode(left?XRNode.LeftHand:XRNode.RightHand);
            if(device.isValid)device.StopHaptics();
        }
    }
}

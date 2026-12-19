package com.bnem.safeeyeskids.distance

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Test

class DistanceMonitorTest {

    // Camera giả lập: f = 500 px. Người lớn (khoảng cách 2 mắt 6,3 cm) ngồi ở 30 cm:
    //   2 mắt   = 500 × 6,3  / 30 = 105 px
    //   mống mắt = 500 × 1,17 / 30 = 19,5 px
    private val focal = 500f

    private fun frame(eye: Float?, iris: Float?, t: Long, yaw: Float? = 0f, f: Float? = focal) =
        FrameMeasurement(eye, iris, if (eye == null && iris == null) null else yaw, f, t)

    private fun DistanceMonitor.cm(m: DistanceMethod) = snapshot.value!!.readings.getValue(m).distanceCm

    @Test
    fun noCalibration_ageAndIrisStillWork() {
        val monitor = DistanceMonitor(initialCalibrationK = null, initialAgeYears = 30)
        monitor.onFrame(frame(eye = 105f, iris = 19.5f, t = 0))

        assertNull(monitor.cm(DistanceMethod.FACE_EYES_CALIBRATED))
        assertEquals(30f, monitor.cm(DistanceMethod.FACE_EYES_AGE)!!, 0.01f)
        assertEquals(30f, monitor.cm(DistanceMethod.IRIS)!!, 0.01f)
    }

    @Test
    fun autoCalibration_learnsFromIris_thenWorksWithoutIris() {
        val monitor = DistanceMonitor(initialCalibrationK = null)
        monitor.onFrame(frame(eye = 105f, iris = 19.5f, t = 0))
        assertNotNull(monitor.autoCalibrationK.value)

        // Sau đó mất mống mắt (vd nheo mắt) nhưng vẫn thấy 2 mắt: A tự hiệu chuẩn vẫn tính được.
        // Lại gần gấp 1,5 → 2 mắt to ra 157,5 px → 20 cm. Chờ >1 giây cho bộ làm mượt quên mẫu cũ.
        monitor.onFrame(frame(eye = 157.5f, iris = null, t = 1_500))
        assertEquals(20f, monitor.cm(DistanceMethod.FACE_EYES_AUTO)!!, 0.01f)
        assertNull(monitor.cm(DistanceMethod.IRIS))
    }

    @Test
    fun autoCalibration_ignoresFramesWithHeadTurned() {
        val monitor = DistanceMonitor(initialCalibrationK = null)
        monitor.onFrame(frame(eye = 105f, iris = 19.5f, t = 0, yaw = 20f))
        assertNull(monitor.autoCalibrationK.value)
    }

    @Test
    fun manualCalibration_hasPriority() {
        val monitor = DistanceMonitor(initialCalibrationK = null)
        monitor.onFrame(frame(eye = 105f, iris = 19.5f, t = 0))
        assertEquals(DistanceMethod.FACE_EYES_AUTO, monitor.snapshot.value!!.primary!!.method)

        assertNotNull(monitor.calibrate())
        monitor.onFrame(frame(eye = 105f, iris = 19.5f, t = 200))
        val primary = monitor.snapshot.value!!.primary!!
        assertEquals(DistanceMethod.FACE_EYES_CALIBRATED, primary.method)
        assertEquals(30f, primary.distanceCm!!, 0.01f)
    }

    @Test
    fun calibrateThenMoveCloser_distanceDrops() {
        val monitor = DistanceMonitor(initialCalibrationK = null)
        monitor.onFrame(frame(eye = 60f, iris = null, t = 0))
        monitor.calibrate()
        monitor.onFrame(frame(eye = 90f, iris = null, t = 1_500))
        assertEquals(20f, monitor.cm(DistanceMethod.FACE_EYES_CALIBRATED)!!, 0.01f)
    }

    @Test
    fun noFace_emptySnapshot_andCannotCalibrate() {
        val monitor = DistanceMonitor(initialCalibrationK = 1_800f)
        monitor.onFrame(frame(eye = 60f, iris = 19.5f, t = 0))
        monitor.onFrame(frame(eye = null, iris = null, t = 200))
        val s = monitor.snapshot.value!!
        assertFalse(s.faceFound)
        assertNull(s.primary)
        assertNull(monitor.calibrate())
    }

    @Test
    fun headTurnedTooFar_noDistance() {
        val monitor = DistanceMonitor(initialCalibrationK = 1_800f)
        monitor.onFrame(frame(eye = 60f, iris = 19.5f, t = 0, yaw = 40f))
        val s = monitor.snapshot.value!!
        assertNull(s.primary)
        assertEquals(40f, s.yawDegrees!!, 0.001f)
    }

    @Test
    fun noFocalLength_onlyCalibratedWorks() {
        // Máy không cung cấp thông số camera → A theo tuổi và B không tính được, A hiệu chuẩn tay vẫn được.
        val monitor = DistanceMonitor(initialCalibrationK = 1_800f)
        monitor.onFrame(frame(eye = 60f, iris = 19.5f, t = 0, f = null))
        assertEquals(30f, monitor.cm(DistanceMethod.FACE_EYES_CALIBRATED)!!, 0.01f)
        assertNull(monitor.cm(DistanceMethod.FACE_EYES_AGE))
        assertNull(monitor.cm(DistanceMethod.IRIS))
    }
    @Test
    fun twoFaces_doesNotAutoCalibrate_butStillMeasures() {
        val monitor = DistanceMonitor(initialCalibrationK = null, initialAgeYears = 30)
        monitor.onFrame(FrameMeasurement(105f, 19.5f, 0f, focal, 0, faceCount = 2, trackingId = 1))

        assertNull(monitor.autoCalibrationK.value) // có 2 người → không học k
        assertEquals(30f, monitor.cm(DistanceMethod.IRIS)!!, 0.01f)
        assertEquals(2, monitor.snapshot.value!!.faceCount)
    }

    @Test
    fun personChanges_smoothingIsNotMixed_andAutoCalibrationRelearns() {
        val monitor = DistanceMonitor(initialCalibrationK = null, initialAgeYears = 30)
        // Người #1 ở 30 cm.
        monitor.onFrame(FrameMeasurement(105f, 19.5f, 0f, focal, 0, faceCount = 1, trackingId = 1))
        assertNotNull(monitor.autoCalibrationK.value)

        // Ngay sau đó (chưa hết cửa sổ làm mượt 1 giây) đổi sang người #2 ở 20 cm.
        monitor.onFrame(FrameMeasurement(157.5f, null, 0f, focal, 200, faceCount = 1, trackingId = 2))

        // Nếu không xóa số cũ, trung bình (105 + 157,5)/2 px sẽ cho ~24 cm – sai.
        assertEquals(20f, monitor.cm(DistanceMethod.FACE_EYES_AGE)!!, 0.01f)
        // k tự hiệu chuẩn của người #1 bị bỏ; người #2 chưa có mống mắt nên chưa học được.
        assertNull(monitor.autoCalibrationK.value)
        assertNull(monitor.cm(DistanceMethod.FACE_EYES_AUTO))
    }

    @Test
    fun samePerson_keepsSmoothing() {
        val monitor = DistanceMonitor(initialCalibrationK = null, initialAgeYears = 30)
        monitor.onFrame(FrameMeasurement(100f, null, 0f, focal, 0, trackingId = 5))
        monitor.onFrame(FrameMeasurement(110f, null, 0f, focal, 200, trackingId = 5))
        // Trung bình 105 px → 30 cm: vẫn làm mượt bình thường khi cùng một người.
        assertEquals(30f, monitor.cm(DistanceMethod.FACE_EYES_AGE)!!, 0.01f)
    }
}

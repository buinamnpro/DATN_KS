package com.bnem.safeeyeskids.distance

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test

class DistanceCalculatorTest {

    @Test
    fun calibrationThenEstimate_sameDistance_returns30cm() {
        val k = DistanceCalculator.calibrationConstant(eyeDistancePx = 60f)
        assertEquals(1800f, k, 0.001f)
        assertEquals(30f, DistanceCalculator.estimateDistanceCm(k, 60f), 0.001f)
    }

    @Test
    fun estimate_halfPixels_meansTwiceAsFar() {
        // Mô hình lỗ kim: kích thước trên ảnh tỉ lệ nghịch với khoảng cách.
        val k = DistanceCalculator.calibrationConstant(60f)
        assertEquals(60f, DistanceCalculator.estimateDistanceCm(k, 30f), 0.001f)
        assertEquals(20f, DistanceCalculator.estimateDistanceCm(k, 90f), 0.001f)
    }

    @Test
    fun correctForYaw_zeroYaw_unchanged() {
        assertEquals(50f, DistanceCalculator.correctForYaw(50f, 0f)!!, 0.001f)
    }

    @Test
    fun correctForYaw_rotatedHead_restoresTrueWidth() {
        // Quay 25°: bề rộng thật 50 px bị co còn 50·cos(25°) ≈ 45.3 px → bù lại về 50.
        val shrunk = 50f * kotlin.math.cos(Math.toRadians(25.0)).toFloat()
        assertEquals(50f, DistanceCalculator.correctForYaw(shrunk, 25f)!!, 0.01f)
    }

    @Test
    fun correctForYaw_tooMuchRotation_returnsNull() {
        assertNull(DistanceCalculator.correctForYaw(50f, 45f))
        assertNull(DistanceCalculator.correctForYaw(50f, -45f))
    }

    @Test(expected = IllegalArgumentException::class)
    fun calibration_zeroPixels_throws() {
        DistanceCalculator.calibrationConstant(0f)
    }

    @Test
    fun distanceFromKnownSize_pinholeFormula() {
        // f = 500 px, vật thật 1,17 cm, trên ảnh 19,5 px → D = 500 × 1,17 / 19,5 = 30 cm
        assertEquals(30f, DistanceCalculator.distanceFromKnownSize(500f, 1.17f, 19.5f), 0.001f)
    }

    @Test
    fun focalLengthPx_fullSensor4by3_scalesToImageWidth() {
        // Cảm biến 4000×3000, rộng 4.8 mm, tiêu cự 3.6 mm → f trên cảm biến = 3000 px.
        // Ảnh 640×480 thu nhỏ đều 0.16 lần → f = 480 px.
        val f = DistanceCalculator.focalLengthPx(
            focalLengthMm = 3.6f, sensorWidthMm = 4.8f, pixelArrayWidth = 4000,
            activeArrayWidth = 4000, activeArrayHeight = 3000,
            imageWidth = 640, imageHeight = 480,
        )
        assertEquals(480f, f, 0.01f)
    }

    @Test
    fun focalLengthPx_wideImageCropsHeight_usesLargerScale() {
        // Ảnh 16:9 (640×360) từ cảm biến 4:3: cắt bớt chiều cao, chiều rộng vẫn đủ → hệ số theo chiều rộng.
        val f = DistanceCalculator.focalLengthPx(
            focalLengthMm = 3.6f, sensorWidthMm = 4.8f, pixelArrayWidth = 4000,
            activeArrayWidth = 4000, activeArrayHeight = 3000,
            imageWidth = 640, imageHeight = 360,
        )
        assertEquals(480f, f, 0.01f)
    }

    @Test
    fun interpupillaryDistance_increasesWithAge() {
        val child = DistanceCalculator.interpupillaryDistanceCm(6)
        val teen = DistanceCalculator.interpupillaryDistanceCm(14)
        val adult = DistanceCalculator.interpupillaryDistanceCm(30)
        assert(child < teen && teen < adult)
        assertEquals(6.3f, adult, 0.001f)
    }
}

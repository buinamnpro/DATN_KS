package com.bnem.safeeyeskids.distance

import android.hardware.camera2.CameraCharacteristics
import androidx.annotation.OptIn
import androidx.camera.camera2.interop.Camera2CameraInfo
import androidx.camera.camera2.interop.ExperimentalCamera2Interop
import androidx.camera.core.Camera

/**
 * Thông số phần cứng của camera (do nhà sản xuất khai báo), dùng để tính f_px
 * mà KHÔNG cần người dùng hiệu chuẩn.
 */
data class CameraIntrinsics(
    val focalLengthMm: Float,
    val sensorWidthMm: Float,
    val pixelArrayWidth: Int,
    val activeArrayWidth: Int,
    val activeArrayHeight: Int,
) {
    /** f_px cho ảnh phân tích có kích thước imageWidth × imageHeight (theo hướng cảm biến). */
    fun focalLengthPx(imageWidth: Int, imageHeight: Int): Float =
        DistanceCalculator.focalLengthPx(
            focalLengthMm, sensorWidthMm, pixelArrayWidth,
            activeArrayWidth, activeArrayHeight, imageWidth, imageHeight,
        )

    companion object {
        /** Đọc thông số từ Camera2 (CameraCharacteristics). Trả về null nếu máy không khai báo đủ. */
        @OptIn(ExperimentalCamera2Interop::class)
        fun from(camera: Camera): CameraIntrinsics? {
            val info = Camera2CameraInfo.from(camera.cameraInfo)
            val focal = info.getCameraCharacteristic(CameraCharacteristics.LENS_INFO_AVAILABLE_FOCAL_LENGTHS)
                ?.firstOrNull() ?: return null
            val physical = info.getCameraCharacteristic(CameraCharacteristics.SENSOR_INFO_PHYSICAL_SIZE)
                ?: return null
            val pixelArray = info.getCameraCharacteristic(CameraCharacteristics.SENSOR_INFO_PIXEL_ARRAY_SIZE)
                ?: return null
            val active = info.getCameraCharacteristic(CameraCharacteristics.SENSOR_INFO_ACTIVE_ARRAY_SIZE)
                ?: return null
            if (focal <= 0f || physical.width <= 0f) return null
            return CameraIntrinsics(
                focalLengthMm = focal,
                sensorWidthMm = physical.width,
                pixelArrayWidth = pixelArray.width,
                activeArrayWidth = active.width(),
                activeArrayHeight = active.height(),
            )
        }
    }
}

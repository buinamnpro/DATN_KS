package com.bnem.safeeyeskids.distance

import kotlin.math.abs
import kotlin.math.cos
import kotlin.math.max

/**
 * Mô hình camera lỗ kim:   D = f_px × W_thật / w_px
 *   - f_px  : tiêu cự của camera, tính bằng pixel của ảnh đang phân tích
 *   - W_thật: kích thước thật của vật (khoảng cách 2 mắt, hoặc đường kính mống mắt)
 *   - w_px  : kích thước của vật đó trên ảnh (pixel)
 *
 * Các cách đo trong đồ án chỉ khác nhau ở chỗ lấy f_px và W_thật từ đâu:
 *   - A hiệu chuẩn tay : đo ở 30 cm → k = f_px × W_thật = 30 × w_px, không cần biết riêng từng số.
 *   - A theo tuổi      : f_px từ thông số camera, W_thật = khoảng cách 2 mắt trung bình theo tuổi.
 *   - B mống mắt       : f_px từ thông số camera, W_thật = 1,17 cm (gần như ai cũng bằng nhau).
 */
object DistanceCalculator {

    const val CALIBRATION_DISTANCE_CM = 30f

    /** Đường kính mống mắt người trưởng thành và trẻ > ~3 tuổi: ~11,7 mm (CLAUDE.md mục 6). */
    const val IRIS_DIAMETER_CM = 1.17f

    /** Quay đầu quá góc này thì bỏ qua lần đo vì sai số lớn. */
    const val MAX_YAW_DEGREES = 30f

    // ---------------- Phần chung ----------------

    /** Công thức lỗ kim: D = f_px × W_thật / w_px (đơn vị của D theo đơn vị của W_thật). */
    fun distanceFromKnownSize(focalLengthPx: Float, realSizeCm: Float, sizePx: Float): Float {
        require(focalLengthPx > 0f && realSizeCm > 0f && sizePx > 0f) { "Các giá trị phải > 0" }
        return focalLengthPx * realSizeCm / sizePx
    }

    /**
     * Khi quay đầu sang ngang một góc yaw, kích thước theo chiều ngang trên ảnh co lại theo cos(yaw)
     * → app tưởng ngồi xa hơn. Chia cho cos(yaw) để bù. Trả về null nếu góc quá lớn (không tin được).
     */
    fun correctForYaw(sizePx: Float, yawDegrees: Float): Float? {
        if (sizePx <= 0f || abs(yawDegrees) > MAX_YAW_DEGREES) return null
        val factor = cos(Math.toRadians(yawDegrees.toDouble())).toFloat()
        return sizePx / factor
    }

    // ---------------- A: hiệu chuẩn tay ----------------

    /** Hiệu chuẩn: ngồi đúng referenceCm, lưu k = referenceCm × w_px (k chính là f_px × W_thật). */
    fun calibrationConstant(
        eyeDistancePx: Float,
        referenceCm: Float = CALIBRATION_DISTANCE_CM,
    ): Float {
        require(eyeDistancePx > 0f) { "eyeDistancePx phải > 0" }
        return referenceCm * eyeDistancePx
    }

    /** D = k / w_px. */
    fun estimateDistanceCm(calibrationK: Float, eyeDistancePx: Float): Float {
        require(calibrationK > 0f && eyeDistancePx > 0f) { "k và eyeDistancePx phải > 0" }
        return calibrationK / eyeDistancePx
    }

    // ---------------- f_px từ thông số camera ----------------

    /**
     * Đổi tiêu cự từ mm (thông số phần cứng) sang pixel của ảnh đang phân tích.
     *
     * 1) Trên cảm biến: f_px = f_mm / bề_rộng_cảm_biến_mm × số_pixel_theo_chiều_rộng.
     * 2) Ảnh phân tích (vd 640×480) được thu nhỏ từ vùng hoạt động của cảm biến, có thể cắt bớt
     *    một chiều cho đúng tỉ lệ khung → hệ số thu nhỏ = max(rộng_ảnh/rộng_vùng, cao_ảnh/cao_vùng).
     */
    fun focalLengthPx(
        focalLengthMm: Float,
        sensorWidthMm: Float,
        pixelArrayWidth: Int,
        activeArrayWidth: Int,
        activeArrayHeight: Int,
        imageWidth: Int,
        imageHeight: Int,
    ): Float {
        require(focalLengthMm > 0f && sensorWidthMm > 0f && pixelArrayWidth > 0) { "Thông số camera không hợp lệ" }
        val focalOnSensorPx = focalLengthMm / sensorWidthMm * pixelArrayWidth
        val scale = max(
            imageWidth.toFloat() / activeArrayWidth,
            imageHeight.toFloat() / activeArrayHeight,
        )
        return focalOnSensorPx * scale
    }

    // ---------------- A: theo tuổi ----------------

    /**
     * Khoảng cách 2 đồng tử trung bình theo tuổi (cm), số liệu GẦN ĐÚNG.
     * TODO(báo cáo): đối chiếu với nghiên cứu nhi khoa (vd MacLachlan & Howland, 2002) trước khi trích dẫn.
     */
    fun interpupillaryDistanceCm(ageYears: Int): Float = when {
        ageYears <= 5 -> 5.0f
        ageYears <= 7 -> 5.2f
        ageYears <= 9 -> 5.4f
        ageYears <= 11 -> 5.6f
        ageYears <= 13 -> 5.8f
        ageYears <= 15 -> 6.0f
        else -> 6.3f // người lớn
    }
}

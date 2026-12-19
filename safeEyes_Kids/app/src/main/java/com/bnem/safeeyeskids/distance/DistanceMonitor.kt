package com.bnem.safeeyeskids.distance

import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlin.math.abs

/**
 * Module độc lập (CLAUDE.md mục 5): nhận số đo thô từng khung hình, tính khoảng cách theo
 * 4 cách, trả ra Flow<DistanceSnapshot>. Không phụ thuộc giao diện hay Android → viết unit test được.
 */
class DistanceMonitor(
    initialCalibrationK: Float?,
    initialAgeYears: Int = DEFAULT_AGE_YEARS,
    smoothingWindowMs: Long = 1_000L,
    autoCalibrationWindowMs: Long = 10_000L,
) {
    // Làm mượt trên số pixel (~1 giây), rồi mới đổi ra cm.
    private val eyeSmoother = MovingAverage(smoothingWindowMs)
    private val irisSmoother = MovingAverage(smoothingWindowMs)

    // k tự hiệu chuẩn lấy trung bình trong ~10 giây gần nhất để ổn định.
    private val autoKSmoother = MovingAverage(autoCalibrationWindowMs)

    private val _calibrationK = MutableStateFlow(initialCalibrationK)
    val calibrationK: StateFlow<Float?> = _calibrationK.asStateFlow()

    private val _autoCalibrationK = MutableStateFlow<Float?>(null)
    val autoCalibrationK: StateFlow<Float?> = _autoCalibrationK.asStateFlow()

    private val _ageYears = MutableStateFlow(initialAgeYears)
    val ageYears: StateFlow<Int> = _ageYears.asStateFlow()

    private val _snapshot = MutableStateFlow<DistanceSnapshot?>(null)
    val snapshot: StateFlow<DistanceSnapshot?> = _snapshot.asStateFlow()

    /** Số theo dõi của người đang được đo ở khung hình trước (giữ cả khi tạm mất mặt). */
    private var currentTrackingId: Int? = null

    fun setAgeYears(age: Int) {
        _ageYears.value = age
    }

    fun onFrame(frame: FrameMeasurement) {
        val t = frame.timestampMs
        // Đổi người (số theo dõi khác) → xóa số đo cũ, để không lấy trung bình khoảng cách
        // của 2 người khác nhau; k tự hiệu chuẩn cũng là của người cũ nên phải học lại.
        val id = frame.trackingId
        if (id != null) {
            if (currentTrackingId != null && id != currentTrackingId) resetForNewPerson()
            currentTrackingId = id
        }
        if (!frame.faceFound) {
            eyeSmoother.reset()
            irisSmoother.reset()
            _snapshot.value = emptySnapshot(t, frame.focalLengthPx)
            return
        }

        val yaw = frame.yawDegrees
        val eyePx = smoothCorrected(eyeSmoother, frame.eyeDistancePx, yaw, t)
        val irisPx = smoothCorrected(irisSmoother, frame.irisDiameterPx, yaw, t)
        val f = frame.focalLengthPx
        val confidence = if (yaw == null) 0.5f else (1f - abs(yaw) / DistanceCalculator.MAX_YAW_DEGREES).coerceIn(0f, 1f)

        // A – hiệu chuẩn tay
        val calibratedCm = ifBoth(_calibrationK.value, eyePx) { k, px ->
            DistanceCalculator.estimateDistanceCm(k, px)
        }
        // A – theo tuổi
        val ageCm = ifBoth(f, eyePx) { focal, px ->
            DistanceCalculator.distanceFromKnownSize(
                focal, DistanceCalculator.interpupillaryDistanceCm(_ageYears.value), px,
            )
        }
        // B – mống mắt
        val irisCm = ifBoth(f, irisPx) { focal, px ->
            DistanceCalculator.distanceFromKnownSize(focal, DistanceCalculator.IRIS_DIAMETER_CM, px)
        }
        // A tự hiệu chuẩn bằng B: chỉ lấy mẫu khi B đáng tin (nhìn gần như thẳng) và trong
        // khung hình chỉ có 1 người (có 2 người thì dễ ghép nhầm mống mắt người này với mắt người kia).
        if (irisCm != null && eyePx != null && yaw != null && abs(yaw) <= AUTO_CALIBRATION_MAX_YAW &&
            frame.faceCount <= 1
        ) {
            _autoCalibrationK.value = autoKSmoother.add(irisCm * eyePx, t)
        }
        val autoCm = ifBoth(_autoCalibrationK.value, eyePx) { k, px ->
            DistanceCalculator.estimateDistanceCm(k, px)
        }

        val readings = mapOf(
            DistanceMethod.FACE_EYES_CALIBRATED to DistanceReading(calibratedCm, DistanceMethod.FACE_EYES_CALIBRATED, confidence, t),
            DistanceMethod.FACE_EYES_AGE to DistanceReading(ageCm, DistanceMethod.FACE_EYES_AGE, confidence, t),
            DistanceMethod.IRIS to DistanceReading(irisCm, DistanceMethod.IRIS, confidence, t),
            DistanceMethod.FACE_EYES_AUTO to DistanceReading(autoCm, DistanceMethod.FACE_EYES_AUTO, confidence, t),
        )
        _snapshot.value = DistanceSnapshot(
            timestampMs = t,
            faceFound = true,
            faceCount = frame.faceCount,
            yawDegrees = yaw,
            eyeDistancePx = eyePx,
            irisDiameterPx = irisPx,
            focalLengthPx = f,
            readings = readings,
            primary = PRIORITY.map { readings.getValue(it) }.firstOrNull { it.distanceCm != null },
        )
    }

    /** Hiệu chuẩn tay với khoảng cách 2 mắt đã làm mượt. Trả về k, hoặc null nếu chưa thấy mặt. */
    fun calibrate(): Float? {
        val px = eyeSmoother.average() ?: return null
        val k = DistanceCalculator.calibrationConstant(px)
        _calibrationK.value = k
        return k
    }

    fun clearCalibration() {
        _calibrationK.value = null
    }

    private fun resetForNewPerson() {
        eyeSmoother.reset()
        irisSmoother.reset()
        autoKSmoother.reset()
        _autoCalibrationK.value = null
    }

    /** Bù góc quay rồi làm mượt; nếu không đo được (null / quay quá nhiều) thì xóa bộ làm mượt. */
    private fun smoothCorrected(smoother: MovingAverage, rawPx: Float?, yaw: Float?, t: Long): Float? {
        val corrected = rawPx?.let { DistanceCalculator.correctForYaw(it, yaw ?: 0f) }
        if (corrected == null) {
            smoother.reset()
            return null
        }
        return smoother.add(corrected, t)
    }

    private fun emptySnapshot(t: Long, f: Float?) = DistanceSnapshot(
        timestampMs = t,
        faceFound = false,
        faceCount = 0,
        yawDegrees = null,
        eyeDistancePx = null,
        irisDiameterPx = null,
        focalLengthPx = f,
        readings = DistanceMethod.entries.associateWith { DistanceReading(null, it, 0f, t) },
        primary = null,
    )

    private inline fun ifBoth(a: Float?, b: Float?, block: (Float, Float) -> Float): Float? =
        if (a != null && b != null) block(a, b) else null

    companion object {
        const val DEFAULT_AGE_YEARS = 8
        const val AUTO_CALIBRATION_MAX_YAW = 10f

        private val PRIORITY = listOf(
            DistanceMethod.FACE_EYES_CALIBRATED,
            DistanceMethod.FACE_EYES_AUTO,
            DistanceMethod.IRIS,
            DistanceMethod.FACE_EYES_AGE,
        )
    }
}

package com.bnem.safeeyeskids.distance

/** Các cách ước lượng khoảng cách được cài để so sánh (CLAUDE.md mục 6). */
enum class DistanceMethod {
    /** A – khoảng cách 2 mắt (ML Kit), phụ huynh hiệu chuẩn tay ở 30 cm. Dùng làm mốc tham chiếu. */
    FACE_EYES_CALIBRATED,

    /** A – khoảng cách 2 mắt, KHÔNG hiệu chuẩn: f_px từ thông số camera + khoảng cách 2 mắt trung bình theo tuổi. */
    FACE_EYES_AGE,

    /** B – đường kính mống mắt (MediaPipe Face Landmarker), không cần hiệu chuẩn. */
    IRIS,

    /** A tự hiệu chuẩn bằng B: khi B đo tốt thì dùng B tính k cho A, sau đó A chạy ổn định. */
    FACE_EYES_AUTO,
}

/**
 * Số đo thô lấy từ MỘT khung hình camera. Chỉ chứa CON SỐ, không chứa ảnh → bảo vệ quyền riêng tư.
 * Trường nào null nghĩa là khung hình đó không đo được trường ấy.
 */
data class FrameMeasurement(
    val eyeDistancePx: Float?,   // khoảng cách 2 mắt trên ảnh (ML Kit)
    val irisDiameterPx: Float?,  // đường kính mống mắt trên ảnh (MediaPipe)
    val yawDegrees: Float?,      // góc quay đầu trái/phải (ML Kit)
    val focalLengthPx: Float?,   // tiêu cự camera tính theo pixel của ảnh này
    val timestampMs: Long,
    /** Số khuôn mặt trong khung hình; ≥ 2 thì không tự hiệu chuẩn (k chỉ đúng cho 1 người). */
    val faceCount: Int = if (eyeDistancePx != null || irisDiameterPx != null) 1 else 0,
    /**
     * Số theo dõi của ML Kit cho khuôn mặt đang đo (cùng người → cùng số qua các khung hình).
     * Đổi số = đổi người → xóa số đo cũ để không trộn khoảng cách của 2 người. null = không biết.
     */
    val trackingId: Int? = null,
) {
    val faceFound: Boolean get() = eyeDistancePx != null || irisDiameterPx != null
}

/** Kết quả của một phương pháp. */
data class DistanceReading(
    val distanceCm: Float?,  // null nếu phương pháp này chưa tính được
    val method: DistanceMethod,
    val confidence: Float,   // 0..1, thấp khi quay đầu nhiều
    val timestampMs: Long,
)

/** Toàn bộ kết quả ở một thời điểm – thứ mà giao diện / trình phát video / file CSV dùng. */
data class DistanceSnapshot(
    val timestampMs: Long,
    val faceFound: Boolean,
    val faceCount: Int,
    val yawDegrees: Float?,
    val eyeDistancePx: Float?,    // đã bù góc quay + làm mượt
    val irisDiameterPx: Float?,   // đã bù góc quay + làm mượt
    val focalLengthPx: Float?,
    val readings: Map<DistanceMethod, DistanceReading>,
    /** Kết quả được dùng để cảnh báo: ưu tiên hiệu chuẩn tay → tự hiệu chuẩn → mống mắt → theo tuổi. */
    val primary: DistanceReading?,
)

package com.bnem.safeeyeskids.distance

/** Khung chữ nhật quanh khuôn mặt, đơn vị pixel trên ảnh. */
data class FaceBox(val left: Float, val top: Float, val right: Float, val bottom: Float) {
    val area: Float get() = (right - left).coerceAtLeast(0f) * (bottom - top).coerceAtLeast(0f)
    val centerX: Float get() = (left + right) / 2f
    val centerY: Float get() = (top + bottom) / 2f
    fun contains(x: Float, y: Float): Boolean = x in left..right && y in top..bottom
}

/** Một mống mắt MediaPipe tìm được: vị trí giữa 2 mống mắt + đường kính (px). */
data class IrisCandidate(val eyesCenterX: Float, val eyesCenterY: Float, val diameterPx: Float)

/**
 * Chọn khuôn mặt cần đo khi khung hình có nhiều người (lỗi phát hiện trong thực nghiệm
 * ngày 20/12: có 2 người thì MediaPipe đo nhầm người ngồi xa → bỏ sót cảnh báo).
 *
 * Quy tắc: MỖI khung hình chọn khuôn mặt GẦN NHẤT (khung mặt to nhất), không "bám" theo ai.
 * Vì sao? Người gần màn hình nhất là người có nguy cơ; nếu app cố bám một người khác,
 * trẻ nhích lại gần có thể bị bỏ sót.
 *
 * Không phụ thuộc Android/ML Kit → viết unit test được.
 */
object FaceSelector {

    /** Chọn phần tử có khung mặt to nhất (gần camera nhất). */
    fun <T> pickNearest(faces: List<T>, box: (T) -> FaceBox): T? = faces.maxByOrNull { box(it).area }

    /**
     * Ghép kết quả MediaPipe với khuôn mặt ML Kit đã chọn: lấy mống mắt có tâm 2 mắt nằm TRONG
     * khung mặt đó (nếu nhiều thì lấy cái gần tâm khung nhất).
     * Không ghép được → null: thà bỏ trống B ở khung hình này còn hơn đo nhầm người.
     */
    fun matchIris(target: FaceBox, candidates: List<IrisCandidate>): IrisCandidate? =
        candidates
            .filter { target.contains(it.eyesCenterX, it.eyesCenterY) }
            .minByOrNull {
                val dx = it.eyesCenterX - target.centerX
                val dy = it.eyesCenterY - target.centerY
                dx * dx + dy * dy
            }
}

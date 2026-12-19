package com.bnem.safeeyeskids.distance

import android.content.Context
import android.graphics.Bitmap
import android.graphics.Matrix
import android.os.SystemClock
import android.util.Log
import androidx.camera.core.ImageAnalysis
import androidx.camera.core.ImageProxy
import com.google.android.gms.tasks.Tasks
import com.google.mediapipe.framework.image.BitmapImageBuilder
import com.google.mediapipe.tasks.core.BaseOptions
import com.google.mediapipe.tasks.core.Delegate
import com.google.mediapipe.tasks.vision.core.RunningMode
import com.google.mediapipe.tasks.vision.facelandmarker.FaceLandmarker
import com.google.mlkit.vision.common.InputImage
import com.google.mlkit.vision.face.FaceDetection
import com.google.mlkit.vision.face.FaceDetectorOptions
import com.google.mlkit.vision.face.FaceLandmark
import kotlin.math.hypot

/**
 * Nhận khung hình từ CameraX và chạy 2 mô hình AI trên CÙNG một ảnh:
 *   - ML Kit Face Detection  → khoảng cách 2 mắt (px) + góc quay đầu  (phương pháp A)
 *   - MediaPipe Face Landmarker → đường kính mống mắt (px)            (phương pháp B)
 * Ảnh chỉ nằm trong bộ nhớ trong lúc phân tích rồi bị hủy, không lưu, không gửi đi (CLAUDE.md mục 9).
 */
class FaceDistanceAnalyzer(
    context: Context,
    // Chỉ phân tích ~5 khung hình/giây để tiết kiệm pin (CLAUDE.md mục 6).
    private val minIntervalMs: Long = 200L,
    private val onResult: (FrameMeasurement) -> Unit,
) : ImageAnalysis.Analyzer {

    /** Được gán sau khi camera mở xong; null nếu máy không khai báo thông số camera. */
    @Volatile
    var cameraIntrinsics: CameraIntrinsics? = null

    private val faceDetector = FaceDetection.getClient(
        FaceDetectorOptions.Builder()
            .setPerformanceMode(FaceDetectorOptions.PERFORMANCE_MODE_FAST)
            .setLandmarkMode(FaceDetectorOptions.LANDMARK_MODE_ALL) // cần điểm mắt trái/phải
            .setMinFaceSize(0.15f)
            // Gắn số theo dõi cho mỗi khuôn mặt → biết khi nào người được đo thay đổi.
            .enableTracking()
            .build(),
    )

    // Nếu nạp mô hình lỗi thì vẫn chạy được phương pháp A.
    private val faceLandmarker: FaceLandmarker? = try {
        FaceLandmarker.createFromOptions(
            context,
            FaceLandmarker.FaceLandmarkerOptions.builder()
                .setBaseOptions(
                    BaseOptions.builder()
                        .setModelAssetPath(MODEL_ASSET)
                        .setDelegate(Delegate.CPU)
                        .build(),
                )
                .setRunningMode(RunningMode.VIDEO) // tận dụng kết quả khung trước → nhanh hơn
                // Tìm tối đa 2 mặt để ghép đúng người với ML Kit (trước đây lấy 1 mặt → có lúc nhầm người).
                .setNumFaces(MAX_FACES)
                .setOutputFaceBlendshapes(false)
                .setOutputFacialTransformationMatrixes(false)
                .build(),
        )
    } catch (e: Exception) {
        Log.e(TAG, "Không nạp được mô hình MediaPipe", e)
        null
    }

    private var lastAnalyzedAt = 0L

    override fun analyze(imageProxy: ImageProxy) {
        val now = SystemClock.elapsedRealtime()
        if (now - lastAnalyzedAt < minIntervalMs) {
            imageProxy.close() // bỏ qua khung hình này
            return
        }
        lastAnalyzedAt = now

        // f_px tính theo kích thước ảnh gốc (hướng cảm biến), trước khi xoay.
        val focalPx = cameraIntrinsics?.focalLengthPx(imageProxy.width, imageProxy.height)
        val bitmap = try {
            uprightBitmap(imageProxy)
        } finally {
            imageProxy.close() // trả bộ đệm cho camera ngay
        }

        try {
            val mlFaces = detectFaces(bitmap)
            val irises = detectIrises(bitmap, now)
            // Chọn người gần nhất theo ML Kit; MediaPipe phải ghép đúng vào khuôn mặt đó.
            val nearest = FaceSelector.pickNearest(mlFaces) { it.box }
            val iris = if (nearest != null) {
                FaceSelector.matchIris(nearest.box, irises)
            } else {
                irises.maxByOrNull { it.diameterPx } // ML Kit không thấy mặt: lấy mống mắt to nhất (gần nhất)
            }
            onResult(
                FrameMeasurement(
                    eyeDistancePx = nearest?.eyeDistancePx,
                    irisDiameterPx = iris?.diameterPx,
                    yawDegrees = nearest?.yawDegrees,
                    focalLengthPx = focalPx,
                    timestampMs = now,
                    faceCount = maxOf(mlFaces.size, irises.size),
                    trackingId = nearest?.trackingId,
                ),
            )
        } catch (e: Exception) {
            Log.w(TAG, "Lỗi phân tích khung hình", e)
            onResult(FrameMeasurement(null, null, null, focalPx, now))
        } finally {
            bitmap.recycle()
        }
    }

    /** Xoay ảnh về đúng chiều đứng để cả hai mô hình nhận diện mặt tốt nhất. */
    private fun uprightBitmap(imageProxy: ImageProxy): Bitmap {
        val raw = imageProxy.toBitmap()
        val rotation = imageProxy.imageInfo.rotationDegrees
        if (rotation == 0) return raw
        val matrix = Matrix().apply { postRotate(rotation.toFloat()) }
        return Bitmap.createBitmap(raw, 0, 0, raw.width, raw.height, matrix, true)
            .also { raw.recycle() }
    }

    private class MlFace(val box: FaceBox, val eyeDistancePx: Float?, val yawDegrees: Float, val trackingId: Int?)

    /** ML Kit: mọi khuôn mặt trong ảnh, kèm khoảng cách 2 mắt (px), góc quay đầu và số theo dõi. */
    private fun detectFaces(bitmap: Bitmap): List<MlFace> {
        // Đang ở luồng nền nên được phép chờ kết quả đồng bộ.
        val faces = Tasks.await(faceDetector.process(InputImage.fromBitmap(bitmap, 0)))
        return faces.map { face ->
            val left = face.getLandmark(FaceLandmark.LEFT_EYE)?.position
            val right = face.getLandmark(FaceLandmark.RIGHT_EYE)?.position
            val b = face.boundingBox
            MlFace(
                box = FaceBox(b.left.toFloat(), b.top.toFloat(), b.right.toFloat(), b.bottom.toFloat()),
                eyeDistancePx = if (left != null && right != null) hypot(left.x - right.x, left.y - right.y) else null,
                yawDegrees = face.headEulerAngleY,
                trackingId = face.trackingId,
            )
        }
    }

    /**
     * MediaPipe: 478 điểm trên mặt; điểm 468–477 là mống mắt.
     * Mỗi mắt có 1 tâm + 4 điểm viền (phải, trên, trái, dưới). Đo theo chiều NGANG (469–471, 474–476)
     * vì chiều dọc hay bị mí mắt che. Lấy trung bình 2 mắt để giảm nhiễu.
     */
    private fun detectIrises(bitmap: Bitmap, timestampMs: Long): List<IrisCandidate> {
        val landmarker = faceLandmarker ?: return emptyList()
        val result = landmarker.detectForVideo(BitmapImageBuilder(bitmap).build(), timestampMs)
        val w = bitmap.width.toFloat()
        val h = bitmap.height.toFloat()
        return result.faceLandmarks().mapNotNull { points ->
            if (points.size < 478) return@mapNotNull null // mô hình không có điểm mống mắt
            // Tọa độ MediaPipe là tỉ lệ 0..1 → nhân với kích thước ảnh để ra pixel.
            fun dist(a: Int, b: Int) = hypot((points[a].x() - points[b].x()) * w, (points[a].y() - points[b].y()) * h)
            IrisCandidate(
                // Điểm 468 và 473 là tâm 2 mống mắt → trung điểm dùng để ghép với khung mặt ML Kit.
                eyesCenterX = (points[468].x() + points[473].x()) / 2f * w,
                eyesCenterY = (points[468].y() + points[473].y()) / 2f * h,
                diameterPx = (dist(469, 471) + dist(474, 476)) / 2f,
            )
        }
    }

    /** Gọi trên đúng luồng phân tích (sau khung hình cuối) để không đóng mô hình khi đang chạy. */
    fun close() {
        faceDetector.close()
        faceLandmarker?.close()
    }

    private companion object {
        const val TAG = "FaceDistanceAnalyzer"
        const val MODEL_ASSET = "face_landmarker.task"
        const val MAX_FACES = 2
    }
}

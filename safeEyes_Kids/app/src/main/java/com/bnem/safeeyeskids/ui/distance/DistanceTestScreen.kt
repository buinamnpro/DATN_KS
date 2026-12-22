package com.bnem.safeeyeskids.ui.distance

import android.Manifest
import android.content.pm.PackageManager
import android.util.Size
import android.widget.Toast
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.camera.core.CameraSelector
import androidx.camera.core.ImageAnalysis
import androidx.camera.core.Preview
import androidx.camera.core.resolutionselector.ResolutionSelector
import androidx.camera.core.resolutionselector.ResolutionStrategy
import androidx.camera.lifecycle.ProcessCameraProvider
import androidx.camera.lifecycle.awaitInstance
import androidx.camera.view.PreviewView
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Slider
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.viewinterop.AndroidView
import androidx.core.content.ContextCompat
import androidx.lifecycle.compose.LocalLifecycleOwner
import com.bnem.safeeyeskids.distance.CalibrationStore
import com.bnem.safeeyeskids.distance.CameraIntrinsics
import com.bnem.safeeyeskids.distance.DistanceCalculator
import com.bnem.safeeyeskids.distance.DistanceMethod
import com.bnem.safeeyeskids.distance.DistanceMonitor
import com.bnem.safeeyeskids.distance.DistanceSnapshot
import com.bnem.safeeyeskids.distance.FaceDistanceAnalyzer
import java.util.concurrent.Executors
import kotlin.math.roundToInt

/** Ngưỡng "quá gần" mặc định (CLAUDE.md mục 2). */
private const val TOO_CLOSE_CM = 30f

private val RED = Color(0xFFD32F2F)
private val GREEN = Color(0xFF2E7D32)
private val ORANGE = Color(0xFFE69500)

/** Tên hiển thị của từng phương pháp, theo thứ tự trong bảng so sánh. */
private val METHOD_LABELS = linkedMapOf(
    DistanceMethod.FACE_EYES_AGE to "A · theo tuổi (không hiệu chuẩn)",
    DistanceMethod.IRIS to "B · mống mắt (không hiệu chuẩn)",
    DistanceMethod.FACE_EYES_AUTO to "A · tự hiệu chuẩn bằng B",
    DistanceMethod.FACE_EYES_CALIBRATED to "A · hiệu chuẩn tay (tham chiếu)",
)

/**
 * Màn hình THỬ NGHIỆM so sánh các cách đo khoảng cách. Sau này DistanceMonitor
 * được dùng lại trong màn xem video của chế độ Trẻ em.
 */
@Composable
fun DistanceTestScreen(modifier: Modifier = Modifier) {
    val context = LocalContext.current
    var hasCameraPermission by remember {
        mutableStateOf(
            ContextCompat.checkSelfPermission(context, Manifest.permission.CAMERA) ==
                PackageManager.PERMISSION_GRANTED,
        )
    }
    val permissionLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.RequestPermission(),
    ) { granted -> hasCameraPermission = granted }

    LaunchedEffect(Unit) {
        if (!hasCameraPermission) permissionLauncher.launch(Manifest.permission.CAMERA)
    }

    if (hasCameraPermission) {
        DistanceMeasureContent(modifier)
    } else {
        Column(
            modifier = modifier.fillMaxSize().padding(24.dp),
            verticalArrangement = Arrangement.Center,
            horizontalAlignment = Alignment.CenterHorizontally,
        ) {
            Text(
                "Ứng dụng cần quyền camera để đo khoảng cách từ mắt đến màn hình.\n" +
                    "Hình ảnh chỉ xử lý trên máy, không lưu và không gửi đi.",
                fontSize = 18.sp,
            )
            Button(
                onClick = { permissionLauncher.launch(Manifest.permission.CAMERA) },
                modifier = Modifier.padding(top = 16.dp),
            ) { Text("Cấp quyền camera") }
        }
    }
}

@Composable
private fun DistanceMeasureContent(modifier: Modifier) {
    val context = LocalContext.current
    val store = remember { CalibrationStore(context) }
    val monitor = remember {
        DistanceMonitor(initialCalibrationK = store.load(), initialAgeYears = store.loadAge())
    }
    val analyzer = remember {
        FaceDistanceAnalyzer(context.applicationContext) { frame -> monitor.onFrame(frame) }
    }

    val snapshot by monitor.snapshot.collectAsState()
    val calibrationK by monitor.calibrationK.collectAsState()
    val ageYears by monitor.ageYears.collectAsState()

    Column(
        modifier = modifier
            .fillMaxSize()
            .verticalScroll(rememberScrollState())
            .padding(16.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(10.dp),
    ) {
        Text("Thử nghiệm đo khoảng cách – so sánh A & B", style = MaterialTheme.typography.titleMedium)

        // Thử nghiệm: ngồi gần 3 giây → dừng video + nhắc bằng giọng nói.
        GuardedVideoPlayer(monitor, Modifier.fillMaxWidth())

        FrontCameraView(
            analyzer = analyzer,
            modifier = Modifier
                .fillMaxWidth()
                .height(160.dp)
                .clip(RoundedCornerShape(16.dp)),
        )

        PrimaryDistance(snapshot)
        MethodComparisonTable(snapshot)

        // Tuổi dùng cho phương pháp "A theo tuổi" (sau này lấy từ hồ sơ trẻ: BirthYear).
        Text(
            "Tuổi người xem: ${if (ageYears >= 16) "người lớn" else "$ageYears tuổi"}" +
                "  →  khoảng cách 2 mắt ≈ %.1f cm".format(DistanceCalculator.interpupillaryDistanceCm(ageYears)),
            style = MaterialTheme.typography.bodySmall,
        )
        Slider(
            value = ageYears.toFloat(),
            onValueChange = { monitor.setAgeYears(it.roundToInt()) },
            onValueChangeFinished = { store.saveAge(monitor.ageYears.value) },
            valueRange = 4f..16f,
            steps = 11,
        )

        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            Button(
                onClick = {
                    val k = monitor.calibrate()
                    if (k != null) {
                        store.save(k)
                        Toast.makeText(context, "Đã hiệu chuẩn ở 30 cm", Toast.LENGTH_SHORT).show()
                    } else {
                        Toast.makeText(context, "Chưa thấy khuôn mặt", Toast.LENGTH_SHORT).show()
                    }
                },
                enabled = snapshot?.eyeDistancePx != null,
            ) { Text("Hiệu chuẩn tay ở 30 cm") }

            OutlinedButton(
                onClick = {
                    monitor.clearCalibration()
                    store.clear()
                },
                enabled = calibrationK != null,
            ) { Text("Xóa") }
        }

        Text(
            "Hiệu chuẩn tay là TÙY CHỌN, chỉ dùng làm mốc so sánh: đặt mắt cách màn hình đúng 30 cm " +
                "bằng thước, nhìn thẳng ~2 giây rồi bấm nút.",
            style = MaterialTheme.typography.bodySmall,
        )

        ExperimentPanel(monitor)
    }
}

/** Số to: kết quả đang được dùng để cảnh báo (theo thứ tự ưu tiên trong DistanceMonitor). */
@Composable
private fun PrimaryDistance(snapshot: DistanceSnapshot?) {
    val primaryCm = snapshot?.primary?.distanceCm
    val (text, color) = when {
        snapshot == null -> "Đang mở camera…" to Color.Gray
        !snapshot.faceFound -> "Không thấy khuôn mặt" to Color.Gray
        primaryCm == null -> "Hãy nhìn thẳng vào màn hình" to ORANGE
        primaryCm < TOO_CLOSE_CM -> "%.0f cm – QUÁ GẦN".format(primaryCm) to RED
        else -> "%.0f cm".format(primaryCm) to GREEN
    }
    Text(
        text,
        fontSize = 36.sp,
        lineHeight = 44.sp,
        fontWeight = FontWeight.Bold,
        color = color,
        textAlign = TextAlign.Center,
    )
    snapshot?.primary?.let {
        Text("đang dùng: ${METHOD_LABELS.getValue(it.method)}", style = MaterialTheme.typography.bodySmall)
    }
}

/** Bảng so sánh các cách đo cùng lúc + số đo thô để kiểm tra. */
@Composable
private fun MethodComparisonTable(snapshot: DistanceSnapshot?) {
    Column(
        modifier = Modifier
            .fillMaxWidth()
            .clip(RoundedCornerShape(12.dp))
            .background(MaterialTheme.colorScheme.surfaceVariant)
            .padding(12.dp),
        verticalArrangement = Arrangement.spacedBy(6.dp),
    ) {
        METHOD_LABELS.forEach { (method, label) ->
            val cm = snapshot?.readings?.get(method)?.distanceCm
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                Text(label, style = MaterialTheme.typography.bodyMedium, modifier = Modifier.weight(1f))
                Text(
                    cm?.let { "%.1f cm".format(it) } ?: "—",
                    style = MaterialTheme.typography.bodyMedium,
                    fontWeight = FontWeight.Bold,
                    color = when {
                        cm == null -> Color.Gray
                        cm < TOO_CLOSE_CM -> RED
                        else -> GREEN
                    },
                )
            }
        }
        val raw = buildList {
            snapshot?.eyeDistancePx?.let { add("2 mắt %.1f px".format(it)) }
            snapshot?.irisDiameterPx?.let { add("mống mắt %.1f px".format(it)) }
            snapshot?.yawDegrees?.let { add("quay %.0f°".format(it)) }
            snapshot?.faceCount?.takeIf { it >= 2 }?.let { add("$it khuôn mặt – đo người gần nhất") }
            add(snapshot?.focalLengthPx?.let { "f = %.0f px".format(it) } ?: "f = chưa có")
        }
        Text(raw.joinToString("  ·  "), style = MaterialTheme.typography.bodySmall)
    }
}

/**
 * Mở camera trước bằng CameraX: một luồng Preview để hiển thị, một luồng ImageAnalysis cho AI.
 * Gắn vào lifecycle của màn hình → app ra nền thì camera tự dừng (tiết kiệm pin).
 */
@Composable
private fun FrontCameraView(analyzer: FaceDistanceAnalyzer, modifier: Modifier) {
    val context = LocalContext.current
    val lifecycleOwner = LocalLifecycleOwner.current
    val previewView = remember {
        PreviewView(context).apply { scaleType = PreviewView.ScaleType.FILL_CENTER }
    }
    // Phân tích ảnh trên luồng riêng để không làm giật giao diện.
    val analysisExecutor = remember { Executors.newSingleThreadExecutor() }

    LaunchedEffect(lifecycleOwner) {
        val cameraProvider = ProcessCameraProvider.awaitInstance(context)
        val preview = Preview.Builder().build().also {
            it.setSurfaceProvider(previewView.surfaceProvider)
        }
        val analysis = ImageAnalysis.Builder()
            // 640×480: đủ rõ cho điểm mắt và mống mắt; sẽ thử hạ xuống khi đo pin.
            .setResolutionSelector(
                ResolutionSelector.Builder()
                    .setResolutionStrategy(
                        ResolutionStrategy(
                            Size(640, 480),
                            ResolutionStrategy.FALLBACK_RULE_CLOSEST_LOWER_THEN_HIGHER,
                        ),
                    )
                    .build(),
            )
            // Chỉ giữ khung hình mới nhất, bỏ khung cũ nếu xử lý không kịp.
            .setBackpressureStrategy(ImageAnalysis.STRATEGY_KEEP_ONLY_LATEST)
            .build()
            .also { it.setAnalyzer(analysisExecutor, analyzer) }

        cameraProvider.unbindAll()
        val camera = cameraProvider.bindToLifecycle(
            lifecycleOwner,
            CameraSelector.DEFAULT_FRONT_CAMERA,
            preview,
            analysis,
        )
        // Đọc thông số camera để tính f_px cho các phương pháp không cần hiệu chuẩn.
        analyzer.cameraIntrinsics = CameraIntrinsics.from(camera)
    }

    DisposableEffect(Unit) {
        onDispose {
            ProcessCameraProvider.getInstance(context).get().unbindAll()
            // Đóng mô hình trên chính luồng phân tích, sau khung hình đang xử lý (nếu có).
            analysisExecutor.execute { analyzer.close() }
            analysisExecutor.shutdown()
        }
    }

    AndroidView(factory = { previewView }, modifier = modifier)
}

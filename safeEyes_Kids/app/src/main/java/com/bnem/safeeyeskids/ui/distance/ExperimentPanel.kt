package com.bnem.safeeyeskids.ui.distance

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Button
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import com.bnem.safeeyeskids.distance.DistanceMethod
import com.bnem.safeeyeskids.distance.DistanceMonitor
import com.bnem.safeeyeskids.experiment.ExperimentCsvFile
import com.bnem.safeeyeskids.experiment.ExperimentRecorder
import com.bnem.safeeyeskids.experiment.ExperimentResult
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

/** Các mốc khoảng cách thật: đo dày quanh ngưỡng 30 cm, vì app chỉ cần quyết định đúng "quá gần" hay không. */
private val TRUE_DISTANCES_CM = listOf(20, 25, 30, 35, 40)

/** Số lần lặp mỗi mốc cho một điều kiện (5 mốc × 4 lần × 3 điều kiện = 60 lượt). */
private const val REPEATS_PER_MARK = 4

/**
 * Phần THỰC NGHIỆM: ngồi đúng mốc theo thước → bấm nút mốc → app bỏ 1 giây đầu (máy rung
 * do vừa chạm), lấy trung bình 3 giây của cả 4 phương pháp và ghi 1 dòng vào CSV.
 */
@Composable
fun ExperimentPanel(monitor: DistanceMonitor, modifier: Modifier = Modifier) {
    val context = LocalContext.current
    val scope = rememberCoroutineScope()
    val csv = remember { ExperimentCsvFile(context.applicationContext) }
    val recorder = remember { ExperimentRecorder() }

    var condition by remember { mutableStateOf("") }
    var recordingCm by remember { mutableStateOf<Int?>(null) }
    var progress by remember { mutableStateOf(0f) }
    var message by remember { mutableStateOf("") }
    var counts by remember { mutableStateOf(emptyMap<Pair<String, Int>, Int>()) }
    var total by remember { mutableStateOf(0) }

    suspend fun refreshCounts() {
        val (c, t) = withContext(Dispatchers.IO) { csv.counts() to csv.totalCount() }
        counts = c
        total = t
    }

    // Mỗi snapshot mới từ DistanceMonitor được đưa vào recorder (chỉ có tác dụng khi đang ghi).
    LaunchedEffect(monitor) {
        refreshCounts()
        monitor.snapshot.collect { snapshot ->
            if (snapshot == null || !recorder.isRecording) return@collect
            progress = recorder.progress(snapshot.timestampMs) ?: 0f
            when (val result = recorder.onSnapshot(snapshot)) {
                null -> Unit
                is ExperimentResult.Failed -> {
                    recordingCm = null
                    message = result.reason
                }
                is ExperimentResult.Success -> {
                    recordingCm = null
                    val trial = withContext(Dispatchers.IO) { csv.append(result.row) }
                    val r = result.row
                    message = "Lượt #$trial – thật ${r.trueDistanceCm} cm: " +
                        ExperimentCsvShortLabels.entries.joinToString("  ") { (m, label) ->
                            "$label ${r.methodCm[m]?.let { "%.1f".format(it) } ?: "—"}"
                        }
                    refreshCounts()
                }
            }
        }
    }

    Column(
        modifier = modifier
            .fillMaxWidth()
            .clip(RoundedCornerShape(12.dp))
            .background(MaterialTheme.colorScheme.secondaryContainer)
            .padding(12.dp),
        verticalArrangement = Arrangement.spacedBy(8.dp),
    ) {
        Text("Thực nghiệm (ghi CSV)", style = MaterialTheme.typography.titleSmall, fontWeight = FontWeight.Bold)
        Text(
            "Đặt mắt đúng mốc theo thước, nhìn thẳng, bấm số tương ứng rồi giữ yên ~4 giây. " +
                "Mỗi mốc đo $REPEATS_PER_MARK lần, giữa các lần đứng dậy ngồi lại.",
            style = MaterialTheme.typography.bodySmall,
        )

        OutlinedTextField(
            value = condition,
            onValueChange = { condition = it },
            label = { Text("Điều kiện (vd: sáng, tối, đeo kính, người 2)") },
            singleLine = true,
            enabled = recordingCm == null,
            modifier = Modifier.fillMaxWidth(),
        )

        Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.spacedBy(4.dp)) {
            TRUE_DISTANCES_CM.forEach { cm ->
                val done = counts[condition.trim() to cm] ?: 0
                Button(
                    onClick = {
                        recorder.start(cm, condition, monitor.ageYears.value)
                        recordingCm = cm
                        progress = 0f
                        message = "Đang ghi mốc $cm cm… giữ yên"
                    },
                    enabled = recordingCm == null,
                    contentPadding = PaddingValues(horizontal = 2.dp, vertical = 8.dp),
                    modifier = Modifier.weight(1f),
                ) {
                    Text("$cm\n$done/$REPEATS_PER_MARK", textAlign = TextAlign.Center)
                }
            }
        }

        if (recordingCm != null) {
            LinearProgressIndicator(progress = { progress }, modifier = Modifier.fillMaxWidth())
        }
        if (message.isNotEmpty()) Text(message, style = MaterialTheme.typography.bodySmall)

        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            if (recordingCm != null) {
                OutlinedButton(onClick = {
                    recorder.cancel()
                    recordingCm = null
                    message = "Đã hủy lượt đo"
                }) { Text("Hủy") }
            } else {
                OutlinedButton(
                    onClick = {
                        scope.launch {
                            val removed = withContext(Dispatchers.IO) { csv.removeLast() }
                            message = if (removed) "Đã xóa lượt đo cuối" else "Chưa có lượt nào"
                            refreshCounts()
                        }
                    },
                    enabled = total > 0,
                ) { Text("Xóa lượt cuối") }
            }
        }

        Text(
            "Đã ghi $total lượt · file: Android/data/${context.packageName}/files/experiments/distance_experiment.csv",
            style = MaterialTheme.typography.bodySmall,
        )
    }
}

/** Nhãn ngắn của từng phương pháp cho dòng kết quả lượt đo. */
private object ExperimentCsvShortLabels {
    val entries = listOf(
        DistanceMethod.FACE_EYES_AGE to "A tuổi",
        DistanceMethod.IRIS to "B",
        DistanceMethod.FACE_EYES_AUTO to "A tự",
        DistanceMethod.FACE_EYES_CALIBRATED to "A tay",
    )
}

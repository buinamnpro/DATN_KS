package com.bnem.safeeyeskids

import android.os.Bundle
import android.view.WindowManager
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Scaffold
import androidx.compose.ui.Modifier
import com.bnem.safeeyeskids.ui.distance.DistanceTestScreen
import com.bnem.safeeyeskids.ui.theme.SafeEyes_KidsTheme

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        // Giữ màn hình sáng trong lúc thử nghiệm đo khoảng cách.
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        setContent {
            SafeEyes_KidsTheme {
                Scaffold(modifier = Modifier.fillMaxSize()) { innerPadding ->
                    // Tạm thời mở thẳng màn thử nghiệm; sau này thay bằng điều hướng 2 chế độ.
                    DistanceTestScreen(modifier = Modifier.padding(innerPadding))
                }
            }
        }
    }
}

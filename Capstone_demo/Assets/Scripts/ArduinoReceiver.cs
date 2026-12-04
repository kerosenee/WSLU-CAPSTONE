using System;
using System.IO.Ports;
using UnityEngine;
using UnityEngine.Video;

public class ArduinoReceiver : MonoBehaviour
{
    [Header("Serial Connection")]
    public string portName = "/dev/cu.usbmodem1101";
    public int baudRate = 115200;

    [Header("VHS Controller")]
    public VHSController vhsController;

    [Header("Temporary Testing")]
    public bool simulatePlayback = true;

    [Header("Playback Speeds")]
    public float visualSearchSpeed = 10f;
    public float rapidSeekSpeed = 60f;
    [Header("Tape Timeline")]
    public float tapeDuration = 7200f;
    public float clipStartTime = 501f;

    private float currentSeekSpeed = 60f;
    private bool preciseSearch = false;

    private SerialPort serialPort;
    private string receiveBuffer = "";

    private int currentTape = 0;
    private double tapeTime = 0;

    private float sendTimer = 0;
    private float videoSeekTimer = 0;

    private string playbackMode = "NO TAPE";
    private bool wasInsideClip = false;
    private bool videoModeChanged = true;


    // CONNECT TO ARDUINO

    void Start()
    {
        try
        {
            serialPort = new SerialPort(
                portName, baudRate
            );

            serialPort.ReadTimeout = 10;
            serialPort.WriteTimeout = 50;
            serialPort.NewLine = "\n";

            serialPort.Open();

            Debug.Log("Arduino connected!");
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                "Arduino not connected. Using keyboard controls."
            );
        }

        if (vhsController != null)
        {
            vhsController.ShowNoTape();

            if (vhsController.videoPlayer != null)
            {
                vhsController.videoPlayer.Prepare();
            }
        }
    }


    // UPDATE

    void Update()
    {
        ReadArduinoMessages();
        HandleKeyboardInput();

        if (simulatePlayback && currentTape != 0)
        {
            UpdateTapeTime();
            UpdateVideoPlayback();
            UpdateUI();

            sendTimer += Time.unscaledDeltaTime;

            if (sendTimer >= 0.1f)
            {
                sendTimer = 0;

                SendTimestamp(tapeTime);
            }
        }
    }


    // RECEIVE ARDUINO MESSAGES

    void ReadArduinoMessages()
    {
        if (serialPort == null || !serialPort.IsOpen)
            return;

        try
        {
            receiveBuffer += serialPort.ReadExisting();

            int newlineIndex;

            while ((newlineIndex =
                receiveBuffer.IndexOf('\n')) >= 0)
            {
                string message = receiveBuffer
                    .Substring(0, newlineIndex)
                    .Trim();

                receiveBuffer = receiveBuffer
                    .Substring(newlineIndex + 1);

                if (message.Length > 0)
                {
                    HandleArduinoMessage(message);
                }
            }

            if (receiveBuffer.Length > 4096)
                receiveBuffer = "";
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                "Serial read error: " + e.Message
            );
        }
    }


    // HANDLE ARDUINO COMMANDS

    void HandleArduinoMessage(string message)
    {
        Debug.Log("Arduino says: " + message);

        // TAPE INSERTED
        if (message.StartsWith("TAPE_INSERTED:"))
        {
            string tapeNumber = message.Substring(
                "TAPE_INSERTED:".Length
            );

            if (int.TryParse(tapeNumber, out int tape))
            {
                currentTape = tape;
                tapeTime = 0;

                preciseSearch = false;
                currentSeekSpeed = rapidSeekSpeed;

                Debug.Log("Tape " + tape + " inserted!");

                SetMode("READY");
            }
        }

        // TAPE REMOVED OR EJECTED
        else if (message == "TAPE_REMOVED" ||
                 message == "EJECT")
        {
            currentTape = 0;
            tapeTime = 0;

            preciseSearch = false;

            SetMode("NO TAPE");

            Debug.Log("Tape ejected or removed!");
        }

        // PLAY
        else if (message == "PLAY" &&
                 currentTape != 0)
        {
            SetMode("PLAY");
        }

        // PAUSE
        else if (message == "PAUSE" &&
                 currentTape != 0)
        {
            SetMode("PAUSE");
        }

        // FAST FORWARD
        else if (message == "FAST_FORWARD" &&
                 currentTape != 0)
        {
            StartSeeking("FF");
        }

        // REWIND
        else if (message == "REWIND" &&
                 currentTape != 0)
        {
            StartSeeking("REW");
        }

        // PHYSICAL REMOVAL AFTER EJECTION
        else if (message == "READY_FOR_TAPE")
        {
            Debug.Log("Ready for another tape.");
        }
    }


    // SELECT SEEKING SPEED

    void StartSeeking(string direction)
    {
        // Preserve speed when switching between FF and REW
        if (playbackMode != "FF" &&
            playbackMode != "REW")
        {
            preciseSearch = playbackMode == "PLAY";

            currentSeekSpeed = preciseSearch
                ? visualSearchSpeed
                : rapidSeekSpeed;
        }

        SetMode(direction);
    }


    // VIRTUAL TAPE TIMELINE

    void UpdateTapeTime()
    {
        double elapsed = Time.unscaledDeltaTime;

        switch (playbackMode)
        {
            case "PLAY":
                tapeTime += elapsed;
                break;

            case "FF":
                tapeTime += elapsed * currentSeekSpeed;
                break;

            case "REW":
                tapeTime -= elapsed * currentSeekSpeed;
                break;
        }

        tapeTime = Math.Max(
            0,
            Math.Min(tapeTime, tapeDuration)
        );

        // Beginning of tape
        if (tapeTime <= 0 &&
            playbackMode == "REW")
        {
            SetMode("READY");
        }

        // End of tape
        if (tapeTime >= tapeDuration &&
            (playbackMode == "FF" ||
             playbackMode == "PLAY"))
        {
            SetMode("READY");
        }
    }


    // CHANGE PLAYBACK MODE

    void SetMode(string mode)
    {
        playbackMode = mode;

        ApplyVHSVisuals();

        if (simulatePlayback)
        {
            ApplyVideoMode();
        }

        if (currentTape != 0)
        {
            SendMode(mode);
            SendTimestamp(tapeTime);
        }

        UpdateUI();
    }


    // UPDATE TV VISUALS

    void ApplyVHSVisuals()
    {
        if (vhsController == null)
            return;

        switch (playbackMode)
        {
            case "NO TAPE":
                vhsController.ShowNoTape();
                break;

            case "READY":
                vhsController.ShowReady();
                break;

            case "PLAY":
                vhsController.ShowPlay();
                break;

            case "PAUSE":
                vhsController.ShowPause();
                break;

            case "FF":
                vhsController.ShowFastForward(
                    preciseSearch
                );
                break;

            case "REW":
                vhsController.ShowRewind(
                    preciseSearch
                );
                break;
        }
    }


    // TEST VIDEO PLAYBACK

    void ApplyVideoMode()
    {
        if (vhsController == null ||
            vhsController.videoPlayer == null)
            return;

        vhsController.videoPlayer.Pause();

        videoModeChanged = true;
        videoSeekTimer = 0;

        UpdateVideoPlayback();
    }


    void UpdateVideoPlayback()
    {
        if (vhsController == null ||
            vhsController.videoPlayer == null)
            return;

        VideoPlayer player = vhsController.videoPlayer;

        if (!player.isPrepared || player.length <= 0)
        {
            vhsController.SetStaticAmount(1f);
            return;
        }

        // Calculate where the recorded footage ends
        double clipEndTime = clipStartTime + player.length;

        // Check whether the current tape position
        // contains recorded footage
        bool insideClip =
            tapeTime >= clipStartTime &&
            tapeTime < clipEndTime;

        // Check whether footage should be displayed
        bool showFootage =
            currentTape != 0 &&
            insideClip &&
            playbackMode != "READY" &&
            playbackMode != "NO TAPE";

        // NO RECORDED FOOTAGE

        if (!showFootage)
        {
            if (player.isPlaying)
                player.Pause();

            vhsController.SetStaticAmount(1f);

            wasInsideClip = false;

            return;
        }

        // RECORDED FOOTAGE

        bool enteredClip = !wasInsideClip;

        wasInsideClip = true;

        // Set the static depending on playback mode
        if ((playbackMode == "FF" ||
            playbackMode == "REW") &&
            !preciseSearch)
        {
            vhsController.SetStaticAmount(0.5f);
        }
        else
        {
            vhsController.SetStaticAmount(0f);
        }

        // NORMAL PLAYBACK

        if (playbackMode == "PLAY")
        {
            if (enteredClip ||
                videoModeChanged ||
                !player.isPlaying)
            {
                SeekVideoToTapeTime();

                player.playbackSpeed = 1f;
                player.Play();
            }
        }

        // PAUSED

        else if (playbackMode == "PAUSE")
        {
            if (player.isPlaying)
                player.Pause();

            if (enteredClip || videoModeChanged)
            {
                SeekVideoToTapeTime();
            }
        }

        // =================================
        // FAST FORWARD / REWIND
        // =================================

        else if (playbackMode == "FF" ||
                playbackMode == "REW")
        {
            if (player.isPlaying)
                player.Pause();

            videoSeekTimer += Time.unscaledDeltaTime;

            float seekInterval = preciseSearch
                ? 0.15f
                : 0.35f;

            if (enteredClip ||
                videoModeChanged ||
                videoSeekTimer >= seekInterval)
            {
                videoSeekTimer = 0;

                SeekVideoToTapeTime();
            }
        }

        videoModeChanged = false;
    }


    void SeekVideoToTapeTime()
    {
        if (vhsController == null ||
            vhsController.videoPlayer == null)
            return;

        VideoPlayer player = vhsController.videoPlayer;

        if (!player.isPrepared ||
            !player.canSetTime ||
            player.length <= 0)
            return;

        double clipTime = tapeTime - clipStartTime;

        if (clipTime >= 0 && clipTime < player.length)
        {
            player.time = clipTime;
        }
    }


    // SEND MESSAGES TO ARDUINO

    public void SendMessageToArduino(string message)
    {
        if (serialPort == null || !serialPort.IsOpen)
            return;

        try
        {
            serialPort.WriteLine(message);
        }
        catch (Exception e)
        {
            Debug.LogWarning(
                "Serial write error: " + e.Message
            );
        }
    }


    public void SendTimestamp(double seconds)
    {
        string timestamp = FormatTimestamp(seconds);

        SendMessageToArduino("TIME:" + timestamp);
    }


    public void SendMode(string mode)
    {
        SendMessageToArduino("MODE:" + mode);
    }


    // TIMESTAMP FORMATTING

    string FormatTimestamp(double seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(
            Math.Max(0, seconds)
        );

        return $"{(int)time.TotalHours:00}:" +
               $"{time.Minutes:00}:" +
               $"{time.Seconds:00}";
    }


    // UPDATE TV TIMESTAMP

    void UpdateUI()
    {
        if (vhsController != null &&
            currentTape != 0)
        {
            vhsController.UpdateTimestamp(tapeTime);
        }
    }

    void HandleKeyboardInput()
{
    // Only use keyboard if Arduino is not connected
    if (serialPort != null && serialPort.IsOpen)
        return;

    // Insert tape
    if (Input.GetKeyDown(KeyCode.I) && currentTape == 0)
    {
        HandleArduinoMessage("TAPE_INSERTED:1");
    }

    // Ignore playback controls if no tape is inserted
    if (currentTape == 0)
        return;

    // Play / Pause
    if (Input.GetKeyDown(KeyCode.Space))
    {
        HandleArduinoMessage(
            playbackMode == "PLAY" ? "PAUSE" : "PLAY"
        );
    }

    // Fast-forward
    if (Input.GetKeyDown(KeyCode.F))
    {
        HandleArduinoMessage("FAST_FORWARD");
    }

    // Rewind
    if (Input.GetKeyDown(KeyCode.R))
    {
        HandleArduinoMessage("REWIND");
    }

    // Eject
    if (Input.GetKeyDown(KeyCode.E))
    {
        HandleArduinoMessage("EJECT");
    }

    // Jump directly to footage for testing
    if (Input.GetKeyDown(KeyCode.T))
    {
        tapeTime = clipStartTime;
        SetMode("PLAY");
    }
}


    // DISCONNECT

    void OnDestroy()
    {
        if (serialPort != null)
        {
            if (serialPort.IsOpen)
            {
                serialPort.Close();
            }

            serialPort.Dispose();
        }
    }
}
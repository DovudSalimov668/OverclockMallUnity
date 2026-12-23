namespace OverclockMall.Backrooms
{
    /// <summary>
    /// The plot. You are Mika. Your brother Daniel built the Fusion Workbench under the mall, and one
    /// night he did not come home. You go after him with his old video camera.
    /// Every line is "WHO: what". Change the text here, nothing else needs to change.
    /// </summary>
    public static class Story
    {
        /// <summary>What Mika says at the beginning of a level.</summary>
        public static readonly string[][] Arrivals =
        {
            new[] { "MIKA: October 31st. The mall is closed. My brother's shift ended nine days ago.", "MIKA: I found his camera under the workbench. It was still recording.", "MIKA: I only leaned against the wall... Where is the mall?" },
            new[] { "MIKA: Concrete. Crates with our name on them. OVERCLOCK MALL, HALL 1.", "MIKA: We don't have a hall 1." },
            new[] { "MIKA: It is so hot here. Something is running, deep down.", "MIKA: Daniel? Is that you walking up there?" },
            new[] { "MIKA: This is where the electricity goes. All of it.", "MIKA: The date on the camera has not changed since I came in." },
            new[] { "MIKA: Offices. The coffee is still warm.", "MIKA: Those people in the corner. They are not moving. Please don't move." },
            new[] { "MIKA: Room 1031. Room 1031. Room 1031.", "MIKA: There is a sign on every door: DO NOT WAKE THE GUESTS." },
            new[] { "MIKA: My lamp is all there is.", "MIKA: Something out there has teeth. It thinks that I am smiling back." },
            new[] { "MIKA: Daniel and I learned to swim in a place like this. Exactly like this.", "MIKA: It takes the rooms out of my head." },
            new[] { "MIKA: The machine. He really built it. It fills the whole hall.", "DANIEL: ...ka? Mika? Is the camera on?" },
            new[] { "DANIEL: The door is at the end. RUN. Don't look back, whatever you hear.", "DANIEL: Even if it sounds like me." }
        };

        /// <summary>Daniel's tapes. Two lie in every level except the last one.</summary>
        public static readonly string[][] Tapes =
        {
            new[] { "DANIEL: Tape one. The Fusion Workbench makes one thing out of two. Everybody loves it.|DANIEL: But last night nobody was here, and it ran by itself.",
                "DANIEL: I measured the back wall. The shop is 30 meters long.|DANIEL: From the inside it is 31. Tomorrow I'll measure again." },
            new[] { "DANIEL: It is 58 meters today. It fuses the mall with itself. Room with room.|DANIEL: I should tell someone. I should have told Mika.",
                "DANIEL: The guard went in to look. I hear his keys.|DANIEL: I have heard them for three days now. He never gets tired." },
            new[] { "DANIEL: Rule one. Walk. It hears running.|DANIEL: Rule two. If it looks at you, get a wall between you and it.",
                "DANIEL: I saw one from close by. It wore the guard's badge.|DANIEL: It didn't want to hurt me. It wanted to be fused." },
            new[] { "DANIEL: The fuses keep each floor closed. Take them out, and the door opens.|DANIEL: But every fuse makes a noise. And they come to look.",
                "DANIEL: I tried to switch the machine off. It asked me a question.|DANIEL: On the screen it said: WITH WHAT?" },
            new[] { "DANIEL: These were visitors. They stood still so that it wouldn't find them.|DANIEL: They stood still for too long.",
                "DANIEL: My hand went through the table today. I'm not tired anymore either.|DANIEL: Mika, if you see this: don't come." },
            new[] { "DANIEL: I slept in one of the rooms. When I woke up, there were two beds.|DANIEL: In the other one lay somebody with my face.",
                "DANIEL: It knocks at night. It knocks the way we did as children.|DANIEL: Three times, then once. Don't open." },
            new[] { "DANIEL: The one that smiles was here before the mall.|DANIEL: The machine didn't make it. The machine let it in.",
                "DANIEL: I leave the camera at the workbench. Someone will find it.|DANIEL: I hope it is not you. I hope it is you." },
            new[] { "DANIEL: I remember the pool. You held on to my neck and were so afraid of the deep end.|DANIEL: I said: I won't let go. Do you remember?",
                "DANIEL: It only builds what we remember. So it needs somebody who remembers.|DANIEL: I think it needs me. I think that is why I can't leave." },
            new[] { "DANIEL: You came. You idiot. You came.|DANIEL: Take the last fuses. Then the machine stops, and the way out stays open for a minute.|MIKA: And you?|DANIEL: ...Take the fuses, Mika.",
                "MIKA: The badge on that thing. It said DANIEL.|DANIEL: That one is what's left of my body. This here is what's left of me.|DANIEL: It will follow you. It only wants to go home as well." },
            new string[0]
        };

        public const string Ending = "MIKA: I'm out. It is morning. The mall is just a mall.|MIKA: Behind the workbench there is only a wall. 30 meters. I measured it.|" +
            "MIKA: I kept his camera. The battery is empty. It has been empty for weeks.|MIKA: It is still recording.|...: Three knocks. Then one.";

        /// <summary>When it caught you, and you wake up.</summary>
        public static readonly string[] Awake =
        {
            "MIKA: ...Where did it carry me?", "MIKA: It let me go. Why did it let me go?", "MIKA: The fuses. I still have the fuses.",
            "DANIEL: Get up, Mika. Get up.", "MIKA: It put me down like something that can break."
        };

        /// <summary>When you tore yourself away.</summary>
        public static readonly string[] Grabbed = { "MIKA: Let go! LET GO!", "MIKA: It had my sleeve!", "DANIEL: Run! It holds on tighter the second time!" };
    }
}

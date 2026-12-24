using UnityEngine;
using static UnityEngine.Mathf;

namespace Astra
{
    // A world-space rig independent of head rotation. All emitters and clips are
    // allocated once. A loop at rest yields its mixer voice until audible again.
    public sealed class WildAudio : MonoBehaviour
    {
        Transform head;
        AudioSource canopy, finches, river, tide, falls, grotto, air, scrape, shift, beat;
        AudioLowPassFilter mist;
        AudioClip lion, eagle, kestrel, stag, wolf;
        AudioSource oceanBed, shoals, splash, bubbles;
        AudioLowPassFilter bankFilter, surfFilter;
        AudioClip dive, surface, fin, flick, click, chirp;
        readonly AudioClip[] strokes = new AudioClip[3], paddles = new AudioClip[3];
        bool inWater;
        float immersion, nextBreath, nextSplash;
        readonly AudioClip[] grass = new AudioClip[6], stone = new AudioClip[3], wade = new AudioClip[3];
        readonly AudioSource[] feet = new AudioSource[4], voices = new AudioSource[4];
        readonly AudioSource[] impact = new AudioSource[4];
        readonly System.Random rng = new System.Random(326);
        string body;
        float stride, shelter, nextCall, still, moving;
        bool surfaceSwim, inJump;
        float resumeStride, boost, effort;
        Vector2 pace;
        int foot, lastStep;
        public int StepCount { get; private set; }

        public static WildAudio Create(Transform listener)
        {
            var sound = new GameObject("Valley acoustics").AddComponent<WildAudio>();
            sound.head = listener;
            sound.Prepare();
            return sound;
        }

        static AudioClip Load(string id)
        {
            var clip = Resources.Load<AudioClip>("WildAudio/" + id);
            if (!clip) Debug.LogError("Missing WildAudio recording " + id);
            // Decode during world creation so the first wingbeat or cave
            // transition doesn't introduce a synchronous load during tracking.
            else if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return clip;
        }

        AudioSource Source(string label, float spatial = 0, bool loop = false)
        {
            var emitter = new GameObject(label);
            emitter.transform.SetParent(transform, false);
            var s = emitter.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.dopplerLevel = 0;
            s.spatialBlend = spatial;
            // Water surrounds the listener. Its gain uses the distance to the
            // nearest bank, independent of the emitter used to pan the signal.
            s.rolloffMode = AudioRolloffMode.Linear;
            s.maxDistance = 4000;
            s.reverbZoneMix = 0;
            s.loop = loop;
            if (loop)
            {
                s.clip = Load(label);
                s.volume = 0;
            }
            return s;
        }

        void Prepare()
        {
            canopy = Source("Canopy", 0, true);
            finches = Source("Finches", 0, true);
            river = Source("Brook", .47f, true);
            tide = Source("Tide", .38f, true);
            falls = Source("Cascade", .58f, true);
            falls.transform.position = new Vector3(14, 12, 94);
            mist = falls.gameObject.AddComponent<AudioLowPassFilter>();
            mist.cutoffFrequency = 6000;
            grotto = Source("Grotto", .38f, true);
            air = Source("Thermal", 0, true);
            scrape = Source("Scrape", 0, true);
            shift = Source("Change form");
            shift.clip = Load("Veil");
            shift.volume = .39f;
            beat = Source("Wing stroke");
            beat.clip = Load("Beat");
            for (int i = 0; i < grass.Length; i++) grass[i] = Load("Step" + i);
            for (int i = 0; i < stone.Length; i++)
            {
                stone[i] = Load("Scuff" + i);
                wade[i] = Load("Wade" + i);
                paddles[i] = Load("Paddle" + i);
            }
            for (int i = 0; i < feet.Length; i++)
            {
                feet[i] = Source("Stride " + i);
                feet[i].priority = 36;
                impact[i] = Source("Landing " + i);
                impact[i].priority = 32;
            }
            beat.priority = 50;
            air.priority = 56;
            for (int i = 0; i < voices.Length; i++)
            {
                var voice = voices[i] = Source("Wildlife " + i, 1);
                voice.minDistance = 2;
                voice.spread = 22;
            }
            lion = Load("Lion");
            eagle = Load("Eagle");
            kestrel = Load("Kestrel");
            stag = Load("Stag");
            wolf = Load("Wolf");
            oceanBed = Source("Pelagic", 0, true);
            shoals = Source("Shoals", .58f, true);
            splash = Source("Waterline");
            bubbles = Source("Exhalation");
            bubbles.clip = Load("Exhale");
            bubbles.volume = .21f;
            bankFilter = river.gameObject.AddComponent<AudioLowPassFilter>();
            surfFilter = tide.gameObject.AddComponent<AudioLowPassFilter>();
            bankFilter.cutoffFrequency = surfFilter.cutoffFrequency = 16000;
            dive = Load("Dive");
            surface = Load("Surface");
            fin = Load("Fin");
            flick = Load("Flick");
            click = Load("Click");
            chirp = Load("Chirp");
            for (int i = 0; i < strokes.Length; i++) strokes[i] = Load("Stroke" + i);
        }

        void OnEnable() => AnimalModel.Downstroke += Wing;
        void OnDisable() => AnimalModel.Downstroke -= Wing;

        void LateUpdate()
        {
            if (!head) Destroy(gameObject);
        }

        static void Fade(AudioSource source, float gain, float amount)
        {
            if (gain < .001f && source.volume == 0) return;
            float value = Lerp(source.volume, gain, amount);
            if (value < .001f && gain < .001f)
            {
                source.volume = 0;
                source.Stop();
                return;
            }
            source.volume = value;
            if (!source.isPlaying && source.clip) source.Play();
        }

        static float Near(float distance, float radius)
        {
            float d = Clamp01(distance / radius);
            return (1 - d) * (1 - d);
        }

        public void Mix(float riverDistance, float seaDistance, float fallsDistance,
                        bool cave, bool digging, float speed, bool flying, string form,
                        bool submerged = false, bool swimming = false,
                        bool jumping = false, float verticalSpeed = 0)
        {
            if (body != form)
            {
                if (body != null)
                {
                    shift.pitch = form == "Human" ? .84f : 1;
                    shift.Play();
                }
                body = form;
                stride = .79f;
                resumeStride = 0;
                boost = effort = 0;
                pace = System.Enum.TryParse(form,out Species kind)
                    ? Creature.SpeedsFor(kind) : new Vector2(2.05f,6.84f);
            }
            float dt = Min(.06f, Time.deltaTime);
            speed = Abs(speed);
            // Follow the same cruise and sprint limits as the character rig.
            boost = MoveTowards(boost,InverseLerp(pace.x,pace.y,speed),5*dt);
            effort = MoveTowards(effort,Clamp01(speed/1.65f),7*dt);
            var p = head.position;
            float waterY = Valley.Water(p.x, p.z);
            float height = Max(0, p.y - waterY - 2);
            Waterline(submerged, p, Max(0, waterY - p.y), dt);
            float mix = 1 - Exp(-dt * 4);
            shelter = Lerp(shelter, cave || digging ? 1 : 0, mix);
            // Leave a little more space for first-person sounds while moving.
            moving = Lerp(moving,Clamp01(speed * 1.1f),1 - Exp(-dt*6));
            float outside = (1 - shelter) * (1 - .17f * moving);
            float land = outside * (1 - InverseLerp(15, 116, p.y)) * (1 - immersion);
            float surf = Near(seaDistance + Max(0, p.y - 2), 80);
            float current = Near(riverDistance + height, 43)
                          * (1 - Valley.Step(204, 232, p.z)) * Valley.Step(-124, -89, p.z);
            float roar = Near(Max(fallsDistance - 18, 0), 165);
            float trees = land * (1 - .82f * surf) * (1 - .45f * roar);
            // Independent cycles keep the chorus sparse and prevent a repeated
            // call from marking every circuit of the canopy recording.
            float chorus = SmoothStep(.04f, .18f, PerlinNoise(Time.time * .076f, 12.7f));
            float landMix = inWater ? 1 - Exp(-dt * 18) : mix;
            Fade(canopy, trees * .21f, landMix);
            Fade(finches, trees * chorus, landMix);
            river.transform.position = new Vector3(Valley.River(p.z), waterY, p.z);
            tide.transform.position = new Vector3(p.x, 0, Valley.Beach(p.x));
            Fade(river, outside * current * Lerp(.26f, .09f, immersion), mix);
            Fade(tide, outside * surf * Lerp(.39f, .15f, immersion), mix);
            Fade(falls, roar * Lerp(.09f, .43f, outside * (1 - immersion)), mix);
            float cutoff = Lerp(750, Lerp(1900, 8800, roar), outside * (1 - immersion));
            if (Abs(mist.cutoffFrequency - cutoff) > 35) mist.cutoffFrequency = cutoff;
            if (cave)
            {
                var entrance = Valley.Mouths[p.x < -35 ? 1 : 0];
                grotto.transform.position = new Vector3(entrance.x + 2, p.y + 1, entrance.y + 21);
            }
            Fade(grotto, cave ? .41f : 0, mix);
            Wind(speed,p.y,verticalSpeed,flying,jumping,outside,dt);
            scrape.pitch = .89f + InverseLerp(0, 5, speed) * .45f;
            Fade(scrape, digging ? .1f + .28f * Clamp01(speed) : 0, 1 - Exp(-dt * 14));
            if (surfaceSwim != swimming)
            {
                surfaceSwim = swimming;
                stride = .82f;
            }
            if (jumping || digging || flying)
            {
                stride = .79f;
                return;
            }
            if (Time.time < resumeStride) return;
            // Head motion and controller readings can pause briefly within a
            // real stride. Preserve progress through those frames.
            if (speed < .12f)
            {
                still += dt;
                if (still > .35f) stride = .79f;
                return;
            }
            still = 0;
            if (inWater || swimming)
            {
                Swim(speed, dt, swimming && !inWater);
                return;
            }
            if (Fish(body)) return;
            bool wet = !cave && (seaDistance < .25f || current > .99f)
                       && p.y > waterY - .2f && p.y < waterY + 1.8f;
            Walk(speed, cave, wet, dt);
        }

        void Wind(float speed, float height, float vertical, bool flying, bool jumping,
                  float outside, float dt)
        {
            float altitude = InverseLerp(19,119,height);
            float gust = PerlinNoise(Time.time*.93f,3.91f);
            float wind, pitch;
            if (jumping)
            {
                if (!inJump)
                    foreach (var step in feet) step.Stop();
                // A running leap keeps a soft rush at the apex. Only the
                // downward component grows into the roar of a long fall.
                float fall = InverseLerp(0,26,-vertical);
                float leap = Clamp01(speed / 6.84f);
                wind = .09f + .09f*leap + (.43f+.08f*gust)*fall;
                pitch = .91f + .14f*leap + .61f*fall;
            }
            else if (flying)
            {
                float flightSpeed = InverseLerp(1,pace.y,speed);
                wind = .085f + altitude*.075f + Sqrt(flightSpeed)*(.42f+.1f*gust);
                pitch = .94f + flightSpeed*.65f + gust*.12f;
            }
            else
            {
                float rush = InverseLerp(2,24,speed);
                wind = .026f + altitude*.095f + rush*.085f;
                pitch = .82f + rush*.23f;
            }
            // Cut the fall wind quickly on impact while leaving normal
            // flight transitions gradual enough to follow acceleration.
            float response = inJump && !jumping ? 34 : jumping ? 10 : 4;
            float fade = 1 - Exp(-dt*response);
            air.pitch = Lerp(air.pitch,pitch,fade);
            Fade(air,outside*wind*(1-immersion) + shelter*.052f,fade);
            inJump = jumping;
        }

        // Called once on contact. A separate pool lets the impact decay even
        // if the camera passes below the waterline on the following frame.
        public void Land(float impactSpeed, bool water)
        {
            float force = InverseLerp(2,24,impactSpeed);
            resumeStride = Time.time + (water ? .32f : .13f);
            stride = .65f;
            if (water)
            {
                nextSplash = Time.time + .84f;
                Impact(0,paddles[rng.Next(paddles.Length)],.32f+.21f*force,.94f-.24f*force);
                Impact(1,dive,.23f+.17f*force,.86f-.17f*force,.035f,-.18f);
                Impact(2,surface,.16f+.19f*force,1.22f-.15f*force,.062f,.22f);
                Impact(3,beat.clip,.12f+.2f*force,.67f-.15f*force);
            }
            else
            {
                Impact(0,grass[rng.Next(grass.Length)],.36f+.13f*force,.90f-.14f*force,0,-.12f);
                Impact(1,stone[rng.Next(stone.Length)],.16f+.16f*force,1.06f-.19f*force,.049f,.14f);
                Impact(2,beat.clip,.09f+.21f*force,.66f-.14f*force,.012f);
            }
        }

        void Impact(int index, AudioClip clip, float volume, float pitch, float delay = 0, float pan = 0)
        {
            var s = impact[index];
            s.clip = clip;
            s.volume = volume;
            s.pitch = pitch;
            s.panStereo = pan;
            if (delay > 0) s.PlayDelayed(delay);
            else s.Play();
        }

        static bool Fish(string species) =>
            species == "ReefTang" || species == "Lionfish" || species == "Moonray";

        void Waterline(bool submerged, Vector3 p, float depth, float dt)
        {
            if (inWater != submerged)
            {
                inWater = submerged;
                stride = .79f;
                nextBreath = Time.time + 1.5f;
                foreach (var voice in voices) voice.Stop();
                foreach (var step in feet) step.Stop();
                // A head bobbing in the wave trough shouldn't restart the splash.
                if (Time.time >= nextSplash)
                {
                    splash.clip = submerged ? dive : surface;
                    splash.volume = Fish(body) ? .13f : .29f;
                    splash.pitch = Variation();
                    splash.Play();
                    nextSplash = Time.time + .65f;
                }
            }
            if (body != "Human" || !submerged)
            {
                if (bubbles.isPlaying) bubbles.Stop();
            }
            else if (Time.time >= nextBreath)
            {
                bubbles.pitch = Variation();
                bubbles.Play();
                nextBreath = Time.time + 4.4f + 1.6f * (float)rng.NextDouble();
            }
            if (!submerged && immersion == 0) return;
            // Exponential frequency sweep avoids a sudden change in timbre.
            immersion = MoveTowards(immersion, submerged ? 1 : 0, dt * 4.3f);
            float cutoff = 16000 * Pow(.036f, immersion);
            if (Abs(bankFilter.cutoffFrequency - cutoff) > 20)
                bankFilter.cutoffFrequency = surfFilter.cutoffFrequency = cutoff;
            float deep = InverseLerp(.3f, 11, depth);
            oceanBed.pitch = 1 - .2f * deep;
            // A stereo bed surrounds the head. High-frequency crackles come
            // from a fixed spot in the nearest reef or river community.
            shoals.transform.position = p.z < -90 ? new Vector3(2, -6, -155) :
                p.z > 35 ? new Vector3(15, -3, 64) : new Vector3(14, -1, 5);
            float nearby = Near(Vector3.Distance(p, shoals.transform.position), 55);
            Fade(oceanBed, immersion * (.29f + deep * .09f), 1);
            Fade(shoals, immersion * (.043f + .12f * nearby), 1);
        }

        void Swim(float speed, float dt, bool surface)
        {
            bool fish = Fish(body);
            bool ray = body == "Moonray";
            float rate;
            if (surface)
                rate = body == "Human" ? Clamp(.74f+.44f*speed,.75f,2.6f)
                    : (body == "Rabbit" ? 2.45f : 1.34f) + effort*.62f;
            else if (fish)
            {
                float dash = Min(.72f,InverseLerp(.2f,ray ? 7 : 4,speed)) + .28f*boost;
                // One soft fin sound per ray sweep, one per pair of tail strokes.
                rate = ray ? Lerp(.27f,.69f,dash) : body == "Lionfish"
                    ? Lerp(.36f,1.2f,dash) : Lerp(.54f,1.55f,dash);
            }
            else rate = Clamp(speed*.56f,.45f,1.68f);
            stride += dt * rate;
            if (stride < 1) return;
            stride %= 1;
            var stroke = feet[foot++ % feet.Length];
            lastStep = (lastStep + rng.Next(1,3)) % 3;
            stroke.clip = surface ? paddles[lastStep] : fish ? fin : strokes[lastStep];
            stroke.panStereo = (foot & 1) == 0 ? .23f : -.23f;
            stroke.pitch = Variation() * (surface ? (body=="Human" ? .94f : 1.21f)
                : ray ? .73f+.15f*boost : fish ? 1.37f+.26f*boost : 1);
            stroke.volume = (surface ? .385f : ray ? .32f : fish ? .21f : .31f) * Lerp(.58f,1,Clamp01(speed));
            stroke.Play();
        }

        void Wing(float power)
        {
            if (power < .12f) return;
            bool giant = body == "Sunwing";
            beat.pitch = (giant ? .59f : body == "Kestrel" ? 1.51f : .96f) * Variation() * (1+.16f*boost);
            beat.volume = (giant ? .41f : body=="Kestrel" ? .235f : .33f) * power * (1+.08f*boost);
            beat.Play();
        }

        float Variation() => .94f + (float)rng.NextDouble() * .12f;

        void Walk(float speed, bool cave, bool wet, float dt)
        {
            bool rabbit = body == "Rabbit";
            float run = Min(.48f+.52f*boost, InverseLerp(rabbit ? 1.2f : 2,rabbit ? 3.6f : 6,speed));
            float cadence = Max(.24f,Sqrt(effort));
            // Two paw contacts per cycle of the four-legged animation, with a
            // shorter gap within the pair once the animal breaks into a gallop.
            float rate = Lerp(2.66f,5.84f,run) * cadence;
            float pitch = .96f, gain = .34f, gallop = 0;
            bool hoof = false;
            switch (body)
            {
                case "Human":
                    run = boost;
                    rate = Min(speed/.88f,Lerp(2.33f,3.3f,run));
                    gain = .395f;
                    break;
                case "Rabbit":
                    rate = Lerp(2.18f,4.1f,run)*cadence;
                    pitch = 1.41f; gain = .265f; break;
                case "Stag":
                    pitch = 1.09f; gain = .35f; gallop = .39f; hoof = true; break;
                case "Wolf":
                    pitch = 1.06f; gain = .32f; gallop = .24f; break;
                case "Lion":
                    pitch = .83f; gain = .385f; gallop = .31f; break;
                case "Moonrunner":
                    pitch = .74f; gain = .37f; gallop = .35f; break;
                case "Eagle": case "Kestrel": case "Sunwing":
                    pitch = body == "Sunwing" ? .91f : 1.39f; gain = .3f; hoof = true; break;
            }
            bool accent = (foot & 1) == 0;
            float interval = 1 + (accent ? 1 : -1) * gallop * run;
            stride += dt*rate;
            if (stride < interval) return;
            stride -= interval;
            AudioClip[] set = wet ? wade : cave || hoof ? stone : grass;
            lastStep = (lastStep + rng.Next(1, set.Length)) % set.Length;
            var clip = set[lastStep];
            if (!clip || clip.loadState != AudioDataLoadState.Loaded) return;
            var step = feet[foot++ % feet.Length];
            step.clip = clip;
            step.pitch = Variation() * pitch * (1 + .09f*run);
            step.panStereo = accent ? -.16f : .16f;
            step.volume = gain * Variation() * (.88f + .12f*effort + .11f*run)
                          * (accent ? 1 : 1 - .46f*gallop);
            step.Play();
            if (step.isPlaying) StepCount++;
        }

        // Calls stay at the place of emission when the player moves or turns.
        public void Call(string species, Vector3 position)
        {
            bool fish = Fish(species);
            if (fish != inWater) return;
            float radius = fish ? 15 : species == "Rabbit" ? 9 : species == "Kestrel" ? 52 : 84;
            if (Time.time < nextCall || shelter > .8f || (head.position - position).sqrMagnitude > radius * radius) return;
            AudioClip clip;
            float pitch = 1, gain = .27f;
            switch (species)
            {
                case "Lion": clip = lion; break;
                case "Wolf": clip = wolf; gain = .2f; break;
                case "Stag": clip = stag; pitch = .77f; break;
                case "Eagle": clip = eagle; gain = .18f; break;
                case "Kestrel": clip = kestrel; pitch = 1.07f; gain = .17f; break;
                case "Moonrunner": clip = stag; pitch = .51f; break;
                case "Sunwing": clip = kestrel; pitch = .46f; break;
                case "Rabbit": clip = stone[rng.Next(stone.Length)]; gain = .11f; pitch = 1.48f; break;
                case "ReefTang": clip = click; gain = .22f; pitch = 1.24f; break;
                case "Lionfish": clip = flick; gain = .21f; pitch = .81f; break;
                case "Moonray": clip = chirp; gain = .17f; pitch = .6f; break;
                default: return;
            }
            foreach (var voice in voices)
            {
                if (voice.isPlaying) continue;
                voice.transform.position = position;
                voice.maxDistance = radius;
                voice.clip = clip;
                voice.pitch = pitch * Variation();
                voice.volume = gain * (1 - shelter);
                voice.Play();
                nextCall = Time.time + 1.7f;
                break;
            }
        }
    }
}

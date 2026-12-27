using System;
using System.Collections.Generic;

namespace HardGraft.Game.People
{
    /// <summary>What people say, by who they are and what's going on. {n}: your name, or theirs where it's them being spoken to.</summary>
    public static class Talk
    {
        static readonly Dictionary<string, string[]> L = new Dictionary<string, string[]>
        {
            // Passing somebody they know.
            ["hiya"] = new[] { "Alright, {n}?", "Morning, {n}.", "Hiya, {n}. You well?", "Now then, {n}.", "{n}! Not seen you in ages." }, ["hiya_late"] = new[] { "Alright, {n}?", "Evening, {n}.", "Hiya, {n}. You well?", "Now then, {n}.", "{n}! Off out?" },
            ["hiya_back"] = new[] { "Not so bad. You?", "Can’t complain.", "Alright, love.", "Surviving.", "Same as ever." },
            ["chat"] = new[] { "So I said to him, I said, you what?", "They’ve put the bus fares up again.", "She’s not well, you know. Not well at all.", "Did you see the match?", "It’s the parking that gets me.", "He’s only gone and done it again.", "I’m not being funny, but.", "Our kid’s started at the college.", "You’ll never guess who I saw.", "Three weeks for a doctor’s appointment." },
            ["chat_older"] = new[] { "It was all works round here, once.", "My knees know when it’s going to rain.", "You can’t get a decent loaf now.", "I’ve been on that road forty years.", "They’ve shut the library early again." },
            ["chat_rain"] = new[] { "It’s not stopped since Tuesday.", "I’ve come out without a coat, haven’t I.", "Lovely weather for ducks." },
            // On the phone.
            ["phone"] = new[] { "Yeah, I’m just walking up now.", "No, I’m not at work. I’m on the way.", "Did you get milk?", "Two minutes. Put the kettle on.", "You’re breaking up.", "I’ll ring you back.", "He said what?" },
            // Work.
            ["police"] = new[] { "Control from foot patrol, all quiet here.", "Received. On our way through now.", "Keep an eye on that lot.", "Morning. Everything alright?" },
            ["post"] = new[] { "Parcel for next door. Always next door.", "Another one that won’t fit the letterbox.", "Mind the dog, it says. Every house.", "Nothing but bills, I’m afraid." },
            ["courier"] = new[] { "Delivery! Anybody in?", "Number twelve? There is no number twelve.", "Sixty more drops after this.", "I’ll leave it with the neighbour." },
            ["rider"] = new[] { "It says the blue door. They’re all blue.", "Order for Dave? Anyone?", "It’s going cold, this." },
            ["warden"] = new[] { "Double yellows, pal. It’s not hard.", "Ticket ran out at ten past.", "I don’t make the rules.", "Loading only, that." }, ["warden_back"] = new[] { "Oi! I was two minutes!", "Haven’t you got anything better to do?", "That’s daylight robbery, that.", "I was only getting a pasty!" },
            ["council"] = new[] { "There’s a bin right there. Right there.", "Clean this morning, this was.", "Chewing gum. Don’t get me started." }, ["bins"] = new[] { "That’s never recycling.", "Mind your backs.", "Who puts a fridge in a wheelie bin?" },
            ["works"] = new[] { "It’s not on the drawings, this.", "Give it five minutes, it’s nearly brew time.", "Who signed this off?", "Pass us the big one. No, the big one." },
            ["medic"] = new[] { "Control, we’re clear and available.", "First break since six this morning.", "Give us a shout if you feel dizzy again." }, ["fire"] = new[] { "Have you tested your smoke alarm?", "Hydrant’s clear on this side.", "Don’t block that, please." },
            ["guard"] = new[] { "Afternoon.", "Can I help you with anything?", "I’ve got my eye on you.", "Bags open on the way out, please." }, ["bus"] = new[] { "Relief’s late again.", "Not in service, love.", "Next one’s in eight minutes. Supposedly." },
            // You.
            ["bump"] = new[] { "Watch it!", "Do you mind?", "Oi, look where you’re going.", "Sorry! Oh. Sorry.", "Steady on." }, ["bump_soft"] = new[] { "Ooh! Sorry, love.", "Sorry, my fault.", "Whoops. You alright?" }, ["bump_hard"] = new[] { "You want to watch where you’re walking, pal.", "Do that again. Go on.", "Are you having a laugh?" },
            ["square"] = new[] { "Right, that’s it. Come on then!", "I told you. Didn’t I tell you?", "Say sorry. No? Right." }, ["crowd"] = new[] { "Can I help you?", "Bit close, mate.", "What are you after?", "Do I know you?" }, ["crowd_nervy"] = new[] { "I’ve not got any money.", "Leave me alone, please.", "I’m just going home." },
            ["weapon"] = new[] { "Is that a… oh my God.", "Put that down, pal.", "I don’t want any trouble.", "He’s got something in his hand!" }, ["weapon_brave"] = new[] { "What d’you think you’re doing with that?", "Put it away before you hurt yourself.", "Big man, eh?" }, ["ring999"] = new[] { "Police, please. There’s somebody with a weapon.", "Yeah, police. He’s right here, in the street.", "I’m ringing them now. I am." },
            ["hurt"] = new[] { "You’re bleeding, love. You want an ambulance?", "What’s happened to you?", "You want to get that looked at.", "Do you need to sit down?" }, ["patch"] = new[] { "Hold still. This’ll sting.", "Let’s have a look at you. There. Keep it clean.", "You want to pack this in, you know. That’s you done." },
            ["dog"] = new[] { "Aw, who’s this then?", "What’s its name?", "Lovely dog, that.", "Can I say hello?" }, ["dog_scared"] = new[] { "Keep it on the lead, will you?", "Is it friendly?", "I’m not good with dogs." }, ["mask"] = new[] { "It’s not even cold.", "What’s with the mask?" }, ["fast"] = new[] { "Where’s the fire?", "Slow down!", "Somebody’s in a hurry." },
            ["robbed"] = new[] { "That’s them! That’s who robbed me!", "You! Stay away from me!", "Somebody stop them! That’s the one!", "Not again. Please, not again." }, ["robbed_brave"] = new[] { "You. I’ve been hoping I’d see you.", "I want my things back.", "I know your face, pal. So do the police." },
            ["friend"] = new[] { "Alright, {n}! Keeping out of trouble?", "{n}! Good to see you.", "There’s {n}. You’re alright, you are.", "Now then, {n}. Thanks for the other day." }, ["post_robbed"] = new[] { "Did you hear? Somebody robbed the postie.", "No post again. Not since they got robbed.", "Who robs a postie? Honestly." }, ["ko"] = new[] { "Give them some room.", "Can you hear me? Stay still for me.", "Alright, you’ve had a knock. Don’t get up." },
            // Handing it over, or not, by what they do.
            ["mug_post"] = new[] { "Take the bag! It’s not worth it, take it!", "It’s only post! Here, have it!", "They tell us just to hand it over. Here." }, ["mug_courier"] = new[] { "Take it! It’s insured, I don’t care!", "Fine! They’ll dock me for that." }, ["mug_rider"] = new[] { "It’s a curry, mate! Take it!", "You’re robbing a takeaway? Go on, then." },
            ["mug_medic"] = new[] { "We’re here to help people! Take it, then!", "Somebody might die for want of that. Are you happy?" }, ["mug_older"] = new[] { "You should be ashamed of yourself.", "That was my husband’s. Take it. Go on." },
            ["fight_works"] = new[] { "Wrong bloke, pal. Come here.", "I carry bricks for a living, sunshine." }, ["fight_fire"] = new[] { "I walk into burning houses. You think I’m scared of you?" }, ["fight_guard"] = new[] { "I was hoping it’d be a quiet shift.", "Control, I’ve got one." },
            ["seen"] = new[] { "Oi! Police! Stay where you are!", "You! Stop right there!", "I saw that. You’re nicked." }, ["stop"] = new[] { "Excuse me. Can I have a word?", "Hold on a second. Over here, please.", "You. Stop there a minute." }, ["stop_run"] = new[] { "Oi! Stop! Police!", "Runner! He’s off!", "Stop there!" },
            ["search_other"] = new[] { "Empty your pockets for me, please.", "Anything on you that you shouldn’t have?", "Where’ve you come from tonight, then?" }, ["searched"] = new[] { "Every time. Every single time.", "I’ve not done owt!", "Go on then, have a look.", "This is harassment, this." }, ["search_done"] = new[] { "Alright. On your way.", "That’s all fine. Mind how you go." },
        };
        public static string Say(string key, double roll, string name = "")
        {
            if (!L.TryGetValue(key, out var l)) return null; return l[Math.Min(l.Length - 1, (int)(roll * l.Length))].Replace("{n}", name);
        }
        public static bool Has(string key) => L.ContainsKey(key);
    }
}

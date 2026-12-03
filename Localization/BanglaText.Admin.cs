namespace ClinicBook.Localization;

// The Bangla words for the clinic's own screens: dashboard, doctors, appointments,
// time slots, patients and settings. The patient screens are in BanglaText.cs.
public static partial class BanglaText
{
    static partial void AddAdminWords(Dictionary<string, string> w)
    {
        // ---- common ----
        w["Mobile"] = "মোবাইল";
        w["Name"] = "নাম";
        w["About"] = "পরিচিতি";
        w["Tagline"] = "ট্যাগলাইন";
        w["Logo"] = "লোগো";
        w["All"] = "সব";
        w["From"] = "শুরু";
        w["To"] = "শেষ";
        w["Filter"] = "ফিল্টার";
        w["Reset"] = "রিসেট";
        w["Save"] = "সংরক্ষণ করুন";
        w["Save changes"] = "পরিবর্তন সংরক্ষণ করুন";
        w["Edit"] = "সম্পাদনা";
        w["Delete"] = "মুছুন";
        w["Confirm"] = "নিশ্চিত করুন";
        w["Actions"] = "কার্যক্রম";
        w["Pages"] = "পৃষ্ঠা";
        w["Previous"] = "আগের";
        w["Next"] = "পরের";
        w["Page {0} of {1}"] = "পৃষ্ঠা {0} / {1}";
        w["Upcoming"] = "আসন্ন";
        w["Visited"] = "দেখা হয়েছে";
        w["Not given"] = "দেওয়া হয়নি";
        w["None told"] = "জানানো হয়নি";
        w["Booked"] = "বুক হয়েছে";
        w["Passed"] = "সময় পার হয়েছে";
        w["Free"] = "ফাঁকা";
        w["Sat"] = "শনি";
        w["Sun"] = "রবি";
        w["Mon"] = "সোম";
        w["Tue"] = "মঙ্গল";
        w["Wed"] = "বুধ";
        w["Thu"] = "বৃহস্পতি";
        w["Fri"] = "শুক্র";

        // ---- admin side menu ----
        w["Admin"] = "অ্যাডমিন";
        w["Admin menu"] = "অ্যাডমিন মেনু";
        w["View website"] = "ওয়েবসাইট দেখুন";

        // ---- dashboard ----
        w["Appointments today"] = "আজকের অ্যাপয়েন্টমেন্ট";
        w["Waiting for confirmation"] = "নিশ্চিতের অপেক্ষায়";
        w["Review them"] = "দেখে নিন";
        w["Appointments, next 7 days"] = "অ্যাপয়েন্টমেন্ট, আগামী ৭ দিন";
        w["Free times, next 7 days"] = "ফাঁকা সময়, আগামী ৭ দিন";
        w["Next 7 days"] = "আগামী ৭ দিন";
        w["{0} appointments on {1}"] = "{1} তারিখে {0}টি অ্যাপয়েন্টমেন্ট";
        w["Busiest doctors"] = "সবচেয়ে ব্যস্ত ডাক্তার";
        w["Appointments in the last and next 30 days"] = "গত ও আগামী ৩০ দিনের অ্যাপয়েন্টমেন্ট";
        w["No appointments yet."] = "এখনও কোনো অ্যাপয়েন্টমেন্ট নেই।";
        w["{0} appointments for {1}"] = "{1}-এর {0}টি অ্যাপয়েন্টমেন্ট";
        w["Today's appointments"] = "আজকের অ্যাপয়েন্টমেন্ট";
        w["No appointments today."] = "আজ কোনো অ্যাপয়েন্টমেন্ট নেই।";

        // ---- all appointments ----
        w["Appointments"] = "অ্যাপয়েন্টমেন্ট";
        w["Download CSV"] = "CSV ডাউনলোড";
        w["Name, mobile, doctor or email"] = "নাম, মোবাইল, ডাক্তার বা ইমেইল";
        w["No appointments match. Try a different search or an earlier \"From\" date."] = "কোনো অ্যাপয়েন্টমেন্ট মেলেনি। অন্যভাবে খুঁজুন, অথবা \"শুরু\" তারিখ আগের দিন দিন।";
        w["Showing {0}-{1} of {2}"] = "{2}টির মধ্যে {0}-{1} দেখানো হচ্ছে";
        w["Appointment confirmed."] = "অ্যাপয়েন্টমেন্ট নিশ্চিত করা হয়েছে।";
        w["Appointment cancelled."] = "অ্যাপয়েন্টমেন্ট বাতিল করা হয়েছে।";
        w["The status of this appointment has already changed."] = "এই অ্যাপয়েন্টমেন্টের অবস্থা আগেই বদলে গেছে।";

        // ---- booking for a walk-in or phone patient ----
        w["New booking"] = "নতুন বুকিং";
        w["Book a time for a patient who phoned or walked in. The booking is confirmed at once."] = "ফোন করে বা সরাসরি আসা রোগীর জন্য সময় বুক করুন। বুকিং সঙ্গে সঙ্গে নিশ্চিত হয়ে যাবে।";
        w["Choose a doctor"] = "ডাক্তার বেছে নিন";
        w["Show free times"] = "ফাঁকা সময় দেখান";
        w["Free times"] = "ফাঁকা সময়";
        w["Account email (optional)"] = "অ্যাকাউন্টের ইমেইল (ঐচ্ছিক)";
        w["Only if the patient already has an account. The booking then shows in their account and they get an email."] = "শুধু যদি রোগীর আগে থেকে অ্যাকাউন্ট থাকে। তখন বুকিং তাঁর অ্যাকাউন্টে দেখা যাবে এবং তিনি ইমেইল পাবেন।";
        w["Choose a time."] = "একটি সময় বেছে নিন।";
        w["No account with this email."] = "এই ইমেইলে কোনো অ্যাকাউন্ট নেই।";
        w["Appointment booked for {0}."] = "{0}-এর জন্য অ্যাপয়েন্টমেন্ট বুক করা হয়েছে।";
        w["Walk-in"] = "সরাসরি";
        w["Book"] = "বুক করুন";

        // ---- doctor login and doctor portal ----
        w["Doctor"] = "ডাক্তার";
        w["Doctor login"] = "ডাক্তারের লগইন";
        w["This doctor can log in to see their own schedule and patients."] = "এই ডাক্তার লগইন করে নিজের সময়সূচি ও রোগী দেখতে পারেন।";
        w["Give this doctor a login to see their own schedule and patients. The doctor can change the password later."] = "নিজের সময়সূচি ও রোগী দেখার জন্য এই ডাক্তারকে একটি লগইন দিন। ডাক্তার পরে পাসওয়ার্ড বদলাতে পারবেন।";
        w["Login email"] = "লগইনের ইমেইল";
        w["Set new password"] = "নতুন পাসওয়ার্ড দিন";
        w["Create login"] = "লগইন তৈরি করুন";
        w["Remove login"] = "লগইন সরান";
        w["Remove the login? The doctor will not be able to log in any more."] = "লগইন সরাবেন? ডাক্তার আর লগইন করতে পারবেন না।";
        w["This doctor already has a login."] = "এই ডাক্তারের আগে থেকেই লগইন আছে।";
        w["The login could not be created."] = "লগইন তৈরি করা যায়নি।";
        w["Login created for {0}."] = "{0}-এর জন্য লগইন তৈরি হয়েছে।";
        w["The password was changed."] = "পাসওয়ার্ড বদলানো হয়েছে।";
        w["The login was removed."] = "লগইন সরানো হয়েছে।";
        w["My schedule"] = "আমার সময়সূচি";
        w["Your login is not linked to a doctor yet. Please ask the clinic."] = "আপনার লগইন এখনও কোনো ডাক্তারের সাথে যুক্ত নয়। অনুগ্রহ করে ক্লিনিকে জানান।";
        w["Next day off"] = "পরের ছুটি";
        w["Patient info"] = "রোগীর তথ্য";
        w["Booked for"] = "বুক করা সময়";
        w["No medical information is available for this patient."] = "এই রোগীর কোনো চিকিৎসা তথ্য নেই।";
        w["Visits with you"] = "আপনার সাথে আগের সাক্ষাৎ";

        // ---- moving an appointment ----
        w["Move"] = "সময় বদলান";
        w["Move appointment"] = "অ্যাপয়েন্টমেন্ট সরান";
        w["Choose a new time with the same doctor."] = "একই ডাক্তারের একটি নতুন সময় বেছে নিন।";
        w["Now booked for"] = "এখন বুক আছে";
        w["Appointment moved."] = "অ্যাপয়েন্টমেন্ট সরানো হয়েছে।";
        w["Your appointment was moved. The clinic will confirm the new time."] = "আপনার অ্যাপয়েন্টমেন্ট সরানো হয়েছে। ক্লিনিক নতুন সময় নিশ্চিত করবে।";
        w["This appointment can no longer be changed."] = "এই অ্যাপয়েন্টমেন্ট আর বদলানো যাবে না।";
        w["Your appointment time was changed"] = "আপনার অ্যাপয়েন্টমেন্টের সময় বদলানো হয়েছে";
        w["Appointment moved"] = "অ্যাপয়েন্টমেন্ট সরানো হয়েছে";
        w["As you asked, your appointment was moved to the time below. The clinic will confirm the new time."] = "আপনার অনুরোধ অনুযায়ী অ্যাপয়েন্টমেন্ট নিচের সময়ে সরানো হয়েছে। ক্লিনিক নতুন সময় নিশ্চিত করবে।";
        w["The clinic moved your appointment"] = "ক্লিনিক আপনার অ্যাপয়েন্টমেন্ট সরিয়েছে";
        w["The clinic moved your appointment to the time below. Please contact us if this time does not suit you."] = "ক্লিনিক আপনার অ্যাপয়েন্টমেন্ট নিচের সময়ে সরিয়েছে। এই সময় না মিললে আমাদের জানান।";

        // ---- days off ----
        w["Days off"] = "ছুটির দিন";
        w["Day off"] = "ছুটি";
        w["Days off: {0}"] = "ছুটির দিন: {0}";
        w["On these days patients cannot book this doctor. Times that were already made are kept and can be booked again when the day off is removed."] = "এই দিনগুলোতে রোগীরা এই ডাক্তারকে বুক করতে পারবেন না। আগে বানানো সময়গুলো থেকে যায়, ছুটি সরালে আবার বুক করা যাবে।";
        w["Add a day off"] = "ছুটির দিন যোগ করুন";
        w["Add day off"] = "ছুটি যোগ করুন";
        w["From date"] = "শুরুর তারিখ";
        w["To date"] = "শেষ তারিখ";
        w["Reason"] = "কারণ";
        w["Leave empty for one day."] = "এক দিনের জন্য ফাঁকা রাখুন।";
        w["Patients see this on the doctor's page, for example Eid holiday."] = "রোগীরা ডাক্তারের পাতায় এটি দেখেন, যেমন ঈদের ছুটি।";
        w["Cancel the appointments on these days and email the patients"] = "এই দিনগুলোর অ্যাপয়েন্টমেন্ট বাতিল করুন এবং রোগীদের ইমেইল করুন";
        w["No days off coming up."] = "সামনে কোনো ছুটির দিন নেই।";
        w["Remove"] = "সরান";
        w["Remove this day off?"] = "এই ছুটি সরাবেন?";
        w["Day off added."] = "ছুটির দিন যোগ করা হয়েছে।";
        w["Day off added. {0} appointments were cancelled and the patients were emailed."] = "ছুটির দিন যোগ করা হয়েছে। {0}টি অ্যাপয়েন্টমেন্ট বাতিল হয়েছে এবং রোগীদের ইমেইল করা হয়েছে।";
        w["Day off added, but {0} appointments on these days are still active. Review them in All appointments."] = "ছুটির দিন যোগ করা হয়েছে, কিন্তু এই দিনগুলোতে {0}টি অ্যাপয়েন্টমেন্ট এখনও চালু আছে। \"সব অ্যাপয়েন্টমেন্ট\" থেকে দেখে নিন।";
        w["Day off removed. The free times on those days can be booked again."] = "ছুটি সরানো হয়েছে। ওই দিনগুলোর ফাঁকা সময় আবার বুক করা যাবে।";
        w["{0} fell on days off and were left out."] = "{0}টি ছুটির দিনে পড়ায় বাদ দেওয়া হয়েছে।";
        w["The doctor is not available on these days:"] = "ডাক্তার এই দিনগুলোতে থাকবেন না:";
        w["The last day cannot be before the first day."] = "শেষ দিন প্রথম দিনের আগে হতে পারে না।";
        w["A day off can be at most one year long."] = "ছুটি সর্বোচ্চ এক বছরের হতে পারে।";

        // ---- doctors ----
        w["Add doctor"] = "ডাক্তার যোগ করুন";
        w["Edit doctor"] = "ডাক্তারের তথ্য বদলান";
        w["Delete doctor"] = "ডাক্তার মুছুন";
        w["Delete {0} ({1})? This cannot be undone."] = "{0} ({1}) কে মুছে ফেলবেন? এটি আর ফেরানো যাবে না।";
        w["Yes, delete"] = "হ্যাঁ, মুছুন";
        w["There are no doctors yet."] = "এখনও কোনো ডাক্তার নেই।";
        w["Fee (Tk)"] = "ফি (টাকা)";
        w["Consultation fee (Tk)"] = "পরামর্শ ফি (টাকা)";
        w["Times"] = "সময়";
        w["{0} was added."] = "{0} যোগ করা হয়েছে।";
        w["{0} was updated."] = "{0}-এর তথ্য বদলানো হয়েছে।";
        w["{0} was deleted."] = "{0} কে মুছে ফেলা হয়েছে।";
        w["{0} has appointments, so the doctor cannot be deleted."] = "{0}-এর অ্যাপয়েন্টমেন্ট আছে, তাই ডাক্তারকে মোছা যাবে না।";

        // ---- time slots ----
        w["Time slots"] = "সময়সূচি";
        w["Time slots: {0}"] = "সময়সূচি: {0}";
        w["Make times from a weekly schedule"] = "সাপ্তাহিক সূচি থেকে সময় বানান";
        w["Choose the days and hours once. The times are made for you. Times that already exist are skipped."] = "দিন আর ঘণ্টা একবার বেছে নিন। সময়গুলো আপনার জন্য বানিয়ে দেওয়া হবে। যে সময় আগে থেকেই আছে তা বাদ যাবে।";
        w["Days"] = "দিন";
        w["{0} min"] = "{0} মিনিট";
        w["Make times"] = "সময় বানান";
        w["Add one time"] = "একটি সময় যোগ করুন";
        w["Add time"] = "সময় যোগ করুন";
        w["No times from today onward."] = "আজ থেকে সামনে কোনো সময় নেই।";
        w["State"] = "অবস্থা";
        w["Delete this time?"] = "এই সময়টি মুছবেন?";
        w["Date and time"] = "তারিখ ও সময়";
        w["Start from"] = "যে তারিখ থেকে";
        w["For how many weeks"] = "কত সপ্তাহের জন্য";
        w["First visit"] = "প্রথম রোগীর সময়";
        w["Last visit ends"] = "শেষ রোগী শেষ হবে";
        w["Minutes per visit"] = "প্রতি রোগীর মিনিট";
        w["Choose a time in the future."] = "ভবিষ্যতের একটি সময় বেছে নিন।";
        w["Time slot added."] = "সময় যোগ করা হয়েছে।";
        w["Time slot deleted."] = "সময় মুছে ফেলা হয়েছে।";
        w["This doctor already has that time slot."] = "এই ডাক্তারের এই সময়টি আগে থেকেই আছে।";
        w["That makes {0} times. Please make at most {1} at once."] = "এতে {0}টি সময় হয়। একবারে সর্বোচ্চ {1}টি বানান।";
        w["No future times fit this schedule."] = "এই সূচিতে ভবিষ্যতের কোনো সময় পাওয়া যায়নি।";
        w["All of these times already exist, so nothing was added."] = "এই সময়গুলো সব আগে থেকেই আছে, তাই নতুন কিছু যোগ হয়নি।";
        w["Added {0} times."] = "{0}টি সময় যোগ করা হয়েছে।";
        w["{0} already existed and were skipped."] = "{0}টি আগে থেকেই ছিল, তাই বাদ দেওয়া হয়েছে।";
        w["The times changed while saving. Nothing was added. Please try again."] = "সংরক্ষণের সময় সময়গুলো বদলে গেছে। কিছু যোগ হয়নি। আবার চেষ্টা করুন।";
        w["This time has booking history, so it cannot be deleted."] = "এই সময়ের বুকিংয়ের ইতিহাস আছে, তাই মোছা যাবে না।";
        w["Choose at least one day."] = "কমপক্ষে একটি দিন বেছে নিন।";
        w["Choose one of the listed lengths."] = "তালিকার একটি সময়কাল বেছে নিন।";
        w["The end time must be after the first visit time."] = "শেষ সময় প্রথম রোগীর সময়ের পরে হতে হবে।";
        w["Choose today or a later date."] = "আজ বা তার পরের একটি তারিখ বেছে নিন।";

        // ---- patients (admin) ----
        w["Patient history"] = "রোগীর ইতিহাস";
        w["Names used in bookings: {0}"] = "বুকিংয়ে ব্যবহৃত নাম: {0}";
        w["Age"] = "বয়স";
        w["{0} years"] = "{0} বছর";
        w["born {0}"] = "জন্ম {0}";
        w["This patient has not filled in a profile yet."] = "এই রোগী এখনও প্রোফাইল পূরণ করেননি।";
        w["Accounts that have made at least one appointment."] = "যেসব অ্যাকাউন্ট থেকে অন্তত একটি অ্যাপয়েন্টমেন্ট নেওয়া হয়েছে।";
        w["Patient name or account email"] = "রোগীর নাম বা অ্যাকাউন্টের ইমেইল";
        w["No patients found."] = "কোনো রোগী পাওয়া যায়নি।";
        w["{0} patients"] = "{0} জন রোগী";
        w["Account"] = "অ্যাকাউন্ট";
        w["Patient names"] = "রোগীর নাম";
        w["Last appointment"] = "শেষ অ্যাপয়েন্টমেন্ট";
        w["+{0} more"] = "+আরও {0}";

        // ---- settings ----
        w["Clinic settings"] = "ক্লিনিকের সেটিংস";
        w["These details appear on every page, in the footer and in the emails patients receive."] = "এই তথ্য প্রতিটি পৃষ্ঠায়, ফুটারে এবং রোগীদের ইমেইলে দেখা যায়।";
        w["Clinic name"] = "ক্লিনিকের নাম";
        w["Contact email"] = "যোগাযোগের ইমেইল";
        w["Brand colour"] = "ব্র্যান্ডের রং";
        w["Sat to Thu, 9 AM - 9 PM"] = "শনি থেকে বৃহস্পতি, সকাল ৯টা - রাত ৯টা";
        w["Logo (PNG, JPG or WebP, up to 512 KB)"] = "লোগো (PNG, JPG বা WebP, সর্বোচ্চ ৫১২ KB)";
        w["Current logo"] = "বর্তমান লোগো";
        w["Remove the logo"] = "লোগো সরিয়ে দিন";
        w["Save settings"] = "সেটিংস সংরক্ষণ করুন";
        w["Settings saved."] = "সেটিংস সংরক্ষণ করা হয়েছে।";
        w["Use only digits, spaces and + - ( )"] = "শুধু সংখ্যা, ফাঁকা জায়গা এবং + - ( ) ব্যবহার করুন";
        w["Choose a colour."] = "একটি রং বেছে নিন।";
        w["This colour is too light: white text on buttons would be hard to read. Choose a darker one."] = "এই রংটি খুব হালকা: বোতামের সাদা লেখা পড়া কঠিন হবে। আরও গাঢ় রং বেছে নিন।";
        w["The logo must be smaller than 512 KB."] = "লোগো ৫১২ KB-এর চেয়ে ছোট হতে হবে।";
        w["The logo must be a PNG, JPG or WebP picture."] = "লোগো PNG, JPG বা WebP ছবি হতে হবে।";
    }
}

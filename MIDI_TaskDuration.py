import matplotlib as mpl
import matplotlib.pyplot as plt
import pandas as pd
import seaborn as sns
import re
from pathlib import Path

# Years of experience = starting age - current age
# Practice hours = avg hours/ week * 52 weeks/ year * total years
# current age is in participants.tsv(column name: age), 
# start age(column name:start_age) and avg practice hours per week(column name:avg_practice_hours) are in phenotype/ Musical_experience.tsv
# Participant ID: participant_id

# Font setting (Optional, but this is the same font as on the paper)
mpl.rcParams.update({
	"font.family": "cmr10",
	"font.serif": ["Computer Modern Roman"],
	"axes.unicode_minus": False,  
	"axes.formatter.use_mathtext": True, 
})

# Matplotlib styling
sns.set_theme(style="whitegrid", context="talk")

# File path: put the path that stores participants.tsv, Musical_experience.tsv
BIDS_ROOT = Path()
participants_path = Path()
musical_experience_path =Path() 

# Read files and merge on participant_id
participants_df = pd.read_csv(participants_path, sep="\t")
musical_experience_df = pd.read_csv(musical_experience_path, sep="\t")

df_exp = pd.merge(participants_df, musical_experience_df, on="participant_id")

for col in ["age", "start_age", "avg_practice_hours"]:
    df_exp[col] = pd.to_numeric(df_exp[col], errors="coerce")

df_exp = df_exp.dropna(subset=["age", "start_age", "avg_practice_hours"]).copy()

# Calculate years of experience and accumulate practice hours
df_exp["Experience_years"] = df_exp["age"] - df_exp["start_age"]
df_exp["Practice_Hours"] = df_exp["avg_practice_hours"] * 52 * df_exp["Experience_years"]


# Read evens files and calculate task durations
results = []

# Find events files under motion/ folder. 
for events_file in sorted(BIDS_ROOT.rglob("sub-*_task-*_events.tsv")):
	if "motion" not in [parts.lower() for parts in events_file.parts]:
		continue

	# Extract participatnt ID and task name
	match = re.match(r"(sub-[^_]+)_task-(.+?)_events$", events_file.stem)

	if match is None:
		continue
	participant_id = match.group(1)
	task = match.group(2)

	# Read events TSV
	events = pd.read_csv(events_file, sep="\t")

	if not {"onset", "duration"}.issubset(events.columns):
		print(f"Missing onset/duration: {events_file}")
		continue

	 # Convert to numeric
	events["onset"] = pd.to_numeric(
	    events["onset"], errors="coerce"
	)	
	events["duration"] = pd.to_numeric(
	    events["duration"], errors="coerce"
	)	
	events = events.dropna(
	    subset=["onset", "duration"]
	)	
	if events.empty:
		print(f"No valid events: {events_file}")
		continue
	
	# Calculate task duration
	task_start = events["onset"].min()
	task_end = (events["onset"] + events["duration"]).max()

	task_duration = task_end - task_start

	results.append({
		"participant_id": participant_id,
		"task": task,
		"TaskDuration": task_duration
	})

duration_df = pd.DataFrame(results)

if duration_df.empty:
	raise ValueError("No valid files were found")


# Merge task duration with participant experience (accumulate practice hours)
df = pd.merge(
	duration_df,
	df_exp[["participant_id", "Experience_years", "Practice_Hours"]],
	on="participant_id",
	how="left"
)

df = df.dropna(subset=["Practice_Hours"]).copy()

# Sort participants by accumulated practice hours
df_sorted = df.sort_values(
	by="Practice_Hours",
	ascending=True
).reset_index(drop=True)

# Plot
sns.set_style("white")

tasks = sorted(df_sorted["task"].unique())

print(f"Tasks found: {tasks}")

for task in tasks:

    # Select current task
    task_df = df_sorted[
        df_sorted["task"] == task
    ].copy()

    # Sort participants by practice hours
    task_df = task_df.sort_values(
        by="Practice_Hours",
        ascending=True
    ).reset_index(drop=True)

    # Skip if no data available
    if task_df.empty:
        continue

    # Create figure
    fig, ax = plt.subplots(
        figsize=(20, 12)
    )

    # Bar plot
    sns.barplot(
        data=task_df,
        x="participant_id",
        y="TaskDuration",
        color="grey",
        capsize=0.2,
        ax=ax
    )

    # Axis labels
    ax.set_xlabel(
        "Participant",
        fontsize=60,
        labelpad=40
    )

    ax.set_ylabel(
        "Task Duration (seconds)",
        fontsize=60,
        labelpad=40
    )

    # Y-axis limit
    ax.set_ylim(0, 400)

    # X-axis formatting
    ax.set_xticklabels(
        ax.get_xticklabels(),
        rotation=90,
        fontsize=55
    )

    ax.tick_params(
        axis="y",
        labelsize=55
    )

    # Plot title
    ax.set_title(
        f"{task}",
        fontsize=60,
        pad=30
    )

    plt.tight_layout()


    plt.show()
 


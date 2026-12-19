using System;
using System.Collections.Generic;
using static LostDrive.Catalog;

namespace LostDrive
{
    // Keep the original mount, job and battery in their original save slots.
    // Each subsequent purchase has its own identity, even while in storage.
    [Serializable]
    public sealed class ArmUnit
    {
        public int section = -1;
        public bool off, recharging;
        public float charge = 100;
        public ArmJob job;
        [NonSerialized] public float retry;
    }

    public sealed partial class Game
    {
        public int ArmCount => Has("arm") ? 1 + s.extraArms.Count : 0;
        public int ArmSection => s.armSection < 0 ? -1 :
            s.armSection == 0 ? Conveyor.Count(this)-1 : s.armSection-1;
        public ArmJob Arm => ArmJobAt(0);
        float armRetry;

        void PrepareArms()
        {
            s.extraArms ??= new List<ArmUnit>();
            s.extraArms.RemoveAll(a => a == null);
            int count=Conveyor.Count(this);
            for(int i=0; i<ArmCount; i++)
            {
                int section=ArmSectionAt(i);
                // A stale or duplicate mount must not overwrite another claw's cargo.
                if(section<0 || section>=count || Conveyor.HasFeeder(this,section) || ArmAt(section)!=i)
                    SetArmMount(i,-1,true);
                else SetArmMount(i,section,false);
            }
        }

        public int ArmSectionAt(int index)
        {
            if(index<0 || index>=ArmCount)return -1;
            if(index==0)return ArmSection;
            int saved=s.extraArms[index-1].section;
            return saved>0 ? saved-1 : -1;
        }

        public int ArmAt(int section)
        {
            if(section<0 || section>=Conveyor.Count(this))return -1;
            for(int i=0,n=ArmCount;i<n;i++)
                if(ArmSectionAt(i)==section)return i;
            return -1;
        }

        public int FreeArmSection()
        {
            for(int i=Conveyor.Count(this)-1;i>=0;i--)
                if(!Conveyor.HasFeeder(this,i) && ArmAt(i)<0)return i;
            return -1;
        }

        public int ArmStock
        {
            get
            {
                int stored=0;
                for(int i=0;i<ArmCount;i++)if(ArmSectionAt(i)<0)stored++;
                return stored;
            }
        }

        public int FindArm(bool stored, int after=-1)
        {
            int count=ArmCount;
            for(int step=1;step<=count;step++)
            {
                int i=(after+step)%count;
                if((ArmSectionAt(i)<0)==stored)return i;
            }
            return -1;
        }

        public bool ArmDisabled(int index) => index==0 ? s.armOff : s.extraArms[index-1].off;
        public void SwitchArm(int index)
        {
            if(ArmSectionAt(index)<0)return;
            if(index==0)s.armOff=!s.armOff;
            else s.extraArms[index-1].off=!s.extraArms[index-1].off;
            Retry(index)=0;
        }

        public ArmJob ArmJobAt(int index)
        {
            if(index<0 || index>=ArmCount)return null;
            var job=index==0 ? s.arm : s.extraArms[index-1].job;
            // Unity may deserialize a null inline class as an empty instance.
            return string.IsNullOrEmpty(job?.kind) ? null : job;
        }

        void SetArmJob(int index,ArmJob job)
        {
            if(index==0)s.arm=job;
            else s.extraArms[index-1].job=job;
        }

        ref float Retry(int index)
        {
            if(index==0)return ref armRetry;
            return ref s.extraArms[index-1].retry;
        }

        public bool BuyArm(int section=-1)
        {
            var item=gear["arm"];
            if(LevelLocked("arm") || !Has(item.req) || money<item.price || section < -1)return false;
            if(section==-1)section=FreeArmSection();
            else if(section>=Conveyor.Count(this) || Conveyor.HasFeeder(this,section) || ArmAt(section)>=0)return false;
            int index=ArmCount;
            if(index==0)s.upgrades.Add("arm");
            else s.extraArms.Add(new ArmUnit());
            s.cost+=item.price;
            SetArmMount(index,section,false);
            string where=section<0 ? "в запасе" : "секция №"+(section+1);
            notify?.Invoke("Роборука №"+(index+1)+" · "+where,"buy",null);
            return true;
        }

        public bool MountArm(int section,int index=0)
        {
            if(index<0 || index>=ArmCount || section<0 || section>=Conveyor.Count(this) ||
               Conveyor.HasFeeder(this,section))return false;
            int existing=ArmAt(section);
            if(existing>=0)return existing==index;
            SetArmMount(index,section,true);
            return true;
        }

        // Conveyor edits remap several indices at once using their pre-edit values.
        public void SetArmMount(int index,int section,bool moved)
        {
            int saved=section<0 ? -1 : section+1;
            if(index==0)s.armSection=saved;
            else s.extraArms[index-1].section=saved;
            if(moved)ArmMoved(index);
        }

        public void ArmMoved(int index=0)
        {
            Retry(index)=0;
            var job=ArmJobAt(index);
            if(job==null)return;
            if(!job.carrying){SetArmJob(index,null);return;}
            int i=ArmSectionAt(index);
            if(i<0)return;
            Pos at=Conveyor.Position(this,i);
            var input=Conveyor.End(at,Conveyor.Turns(this,i),false);
            job.x=input.x; job.z=input.z;
            job.y=ground.Get(at.x,at.z)+.94f+Conveyor.Elevation(this,i);
            job.elapsed=ArmJob.Drop;
        }
    }
}
